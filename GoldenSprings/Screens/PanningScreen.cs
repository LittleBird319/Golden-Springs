using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>One panning session: pick a spot, then press Enter for each pan until her strength runs out.</summary>
public sealed class PanningScreen : IScreen, IReadableScreen
{
    private enum Phase { ChooseSpot, Panning }

    private readonly Announcer _speech;
    private readonly Character _character;
    private readonly Action<string> _onDone;
    private readonly Action _onBack;
    private readonly Random _rng = new();
    private Phase _phase;
    private int _spotIndex;
    private Rules.Spot _spot = Rules.Spots[0];
    private int _pansLeft;
    private int _total;
    private int _finds;
    private string _lastText = "";

    /// <param name="onDone">Called with a summary when the session is over, after time has passed.</param>
    /// <param name="onBack">Called when she leaves without panning.</param>
    public PanningScreen(Announcer speech, Character character, Action<string> onDone, Action onBack)
    {
        _speech = speech;
        _character = character;
        _onDone = onDone;
        _onBack = onBack;
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    public void Enter()
    {
        _phase = Phase.ChooseSpot;
        _spotIndex = 0;
        _lastText = "Where will you pan? Use Up and Down, Home and End, or the first letter, then press Enter. T tests a spot for free. Escape goes back. " + DescribeSpot();
        _speech.Speak(_lastText);
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        return _phase == Phase.ChooseSpot ? HandleSpot(key, modifiers) : HandlePanning(key);
    }

    private bool HandleSpot(Keys key, Keys modifiers)
    {
        var moved = ListNavigator.Move(key, modifiers, Rules.Spots.Select(s => s.Name).ToList(), _spotIndex);
        if (moved != null)
        {
            _spotIndex = moved.Value;
            _lastText = DescribeSpot();
            _speech.Speak(_lastText);
            return true;
        }
        switch (key)
        {
            case Keys.T:
                _lastText = Rules.TestPan(_character, Rules.Spots[_spotIndex], _rng);
                _speech.Speak(_lastText);
                return true;
            case Keys.Escape:
                _onBack();
                return true;
            case Keys.Enter:
                StartPanning();
                return true;
        }
        return false;
    }

    private string DescribeSpot()
    {
        var s = Rules.Spots[_spotIndex];
        return $"{s.Name}, {_spotIndex + 1} of {Rules.Spots.Length}. {s.Description}";
    }

    private void StartPanning()
    {
        _spot = Rules.Spots[_spotIndex];
        _pansLeft = Rules.PansPerSession(_character);
        _total = _finds = 0;
        _phase = Phase.Panning;
        _lastText = $"You wade into the creek at the {_spot.Name.ToLowerInvariant()}. You have strength for {_pansLeft} pans. " +
                    "Press Enter to pan, or Escape to stop early.";
        _speech.PlayAmbient("creek");
        _speech.Speak(_lastText);
    }

    private bool HandlePanning(Keys key)
    {
        if (key == Keys.Enter) { PanOnce(); return true; }
        if (key == Keys.Escape) { Finish(stoppedEarly: true); return true; }
        return false;
    }

    private void PanOnce()
    {
        _pansLeft--;
        string result;
        if (_rng.Next(100) < Rules.FindChance(_character, _spot))
        {
            int grains = Rules.Grains(_character, _spot, _rng);
            int room = Rules.PokeRoom(_character) - _total;
            int kept = Math.Min(grains, Math.Max(0, room));
            _total += kept;
            if (kept > 0) _finds++;
            result = $"You swirl the pan and gold glints in the black sand. You find {Rules.SpokenGold(grains)}.";
            if (kept < grains)
                result += kept == 0
                    ? " Your poke is full, so you have to leave it in the creek."
                    : $" Your poke is nearly full, so you keep {Rules.SpokenGold(kept)} and leave the rest in the creek.";
        }
        else
        {
            result = "You swirl the pan, and find only sand and gravel.";
        }

        if (_pansLeft <= 0)
        {
            _lastText = result;
            Finish(stoppedEarly: false);
            return;
        }
        _lastText = $"{result} {_pansLeft} {(_pansLeft == 1 ? "pan" : "pans")} left.";
        _speech.Speak(_lastText);
    }

    private void Finish(bool stoppedEarly)
    {
        _character.GoldGrains += _total;
        int levelBefore = Rules.PanningLevel(_character);
        var notes = Rules.EndSession(_character, _finds > 0);
        var lead = stoppedEarly ? "You climb out of the creek early. " : _lastText + " Your arms are tired, so you climb out of the creek. ";
        var summary = lead + (_total > 0
            ? $"This session you found {Rules.SpokenGold(_total)}."
            : "This session you found no gold.");
        if (Rules.PanningLevel(_character) > levelBefore)
            summary += $" Your panning has improved. You are now level {Rules.PanningLevel(_character)}.";
        if (notes.Length > 0) summary += " " + notes;
        _onDone(summary);
    }
}

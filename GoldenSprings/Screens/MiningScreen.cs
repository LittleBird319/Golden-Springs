using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>One mining session at the rock face: press Enter to swing the pick until her strength runs out. Heavier work than panning, with bigger finds.</summary>
public sealed class MiningScreen : IScreen, IReadableScreen
{
    private readonly Announcer _speech;
    private readonly Character _character;
    private readonly Action<string> _onDone;
    private readonly Random _rng = new();
    private int _swingsLeft;
    private int _total;
    private readonly Rules.Haul _haul = new();
    private string _lastText = "";

    public MiningScreen(Announcer speech, Character character, Action<string> onDone)
    {
        _speech = speech;
        _character = character;
        _onDone = onDone;
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    public void Enter()
    {
        _swingsLeft = _character.SessionMineSwingsLeft > 0 ? _character.SessionMineSwingsLeft : Rules.SwingsPerSession(_character);
        _speech.SetScenePan(0f);
        _speech.PlayBackground("rockface");
        _lastText = $"You climb to the rock face and set your feet. You have strength for {Say.Count(_swingsLeft, "swing")}. Press Enter to swing the pick, or Escape to stop.";
        _speech.Speak(_lastText);
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.Enter) { Swing(); return true; }
        if (key == Keys.Escape) { Finish(alreadyHeard: true); return true; }
        return false;
    }

    private void Swing()
    {
        _swingsLeft--;
        Rules.TireSwing(_character);
        string sound;
        string text;
        if (_rng.Next(100) < Rules.SwingChance(_character))
        {
            int grains = Rules.SwingGrains(_character, _rng);
            int kept = Math.Min(grains, Math.Max(0, Rules.PokeRoom(_character) - _total));
            _total += kept;
            _haul.Add(kept);
            Rules.AddEffort(_character, 2, 2);
            sound = "find-nugget";
            text = $"The rock splits and gold shows in the seam. You pry loose {(Rules.KindOfFind(grains) == "nugget" ? $"a nugget of {Say.Count(grains, "grain")}" : Rules.SpokenGold(grains))}.";
            if (kept < grains) text += kept == 0 ? " Your poke is full, so the rest stays in the rock." : $" Your poke is nearly full, so you keep {Rules.SpokenGold(kept)}.";
        }
        else
        {
            sound = "find-sand";
            text = "The pick rings off plain rock. Nothing here.";
        }
        if (_swingsLeft <= 0 || Rules.PokeRoom(_character) - _total <= 0)
        {
            _lastText = text;
            _speech.LeadWith(sound);
            Finish(alreadyHeard: false);
            return;
        }
        _lastText = $"{text} {Say.Count(_swingsLeft, "swing")} left.";
        _speech.SoundsThenSpeak(new[] { sound }, _lastText);
    }

    private void Finish(bool alreadyHeard)
    {
        _haul.ApplyTo(_character);
        var lead = alreadyHeard ? "" : _lastText + " ";
        if (_swingsLeft > 0)
        {
            _character.SessionMineSwingsLeft = _swingsLeft;
            var so = _total > 0 ? $"So far you took {Rules.SpokenGold(_total)} from the rock." : "So far you took no gold from the rock.";
            _onDone($"{lead}You come down from the rock face. {so} You still have strength for {Say.Count(_swingsLeft, "more swing")} before the day moves on.");
            return;
        }
        _character.SessionMineSwingsLeft = 0;
        var notes = Rules.EndSession(_character, _total > 0);
        var summary = $"{lead}You come down from the rock face. " +
                      (_total > 0 ? $"This session you took {Rules.SpokenGold(_total)} from the rock." : "This session you took no gold from the rock.");
        if (notes.Length > 0) summary += " " + notes;
        _onDone(summary);
    }
}

using GoldenSprings.Characters;
using GoldenSprings.Saving;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>One panning session: pick a spot, then press Enter for each pan until her strength runs out.</summary>
public sealed class PanningScreen : IScreen, IReadableScreen, ILetterList
{
    private enum Phase { ChooseSpot, Panning }

    private readonly Announcer _speech;
    private readonly Settings _settings;
    private readonly Character _character;
    private readonly Action<string> _onDone;
    private readonly Action _onBack;
    private readonly Random _rng = new();
    private Phase _phase;
    private int _spotIndex;
    private readonly Rules.Spot[] _spots;
    private Rules.Spot _spot;
    private int _events;
    private int _levelAtStart;
    private int _pansLeft;
    private int _total;
    private int _finds;
    private string _lastText = "";

    /// <param name="onDone">Called with a summary when the session is over, after time has passed.</param>
    /// <param name="onBack">Called when she leaves without panning.</param>
    public PanningScreen(Announcer speech, Settings settings, Character character, string water, Action<string> onDone, Action onBack)
    {
        _speech = speech;
        _settings = settings;
        _character = character;
        _onDone = onDone;
        _onBack = onBack;
        _spots = Rules.SpotsFor(character).Where(s => s.Name == water).DefaultIfEmpty(Rules.Spots[0]).ToArray();
        _spot = _spots[0];
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    public bool HasItemFor(Keys key) => _phase == Phase.ChooseSpot && ListNavigator.StartsAny(key, _spots.Select(s => s.Name));

    /// <summary>Set when she pressed A on the street: she climbs in and does all her pans at once.</summary>
    public bool AutoAtStart { get; init; }

    public void Enter()
    {
        _phase = Phase.ChooseSpot;
        _speech.SetScenePan(0f);
        _spotIndex = 0;
        // She has already chosen where to pan, so with one spot she wades straight in.
        if (_spots.Length == 1 && !Rules.SpotClosed(_character, _spots[0])) { StartPanning(); return; }
        _lastText = (ShowHints
            ? "Press Enter to wade in and pan here. T tests the gravel for free. Escape goes back. "
            : "") + DescribeSpot();
        _speech.Speak(_lastText);
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        return _phase == Phase.ChooseSpot ? HandleSpot(key, modifiers) : HandlePanning(key);
    }

    private bool HandleSpot(Keys key, Keys modifiers)
    {
        var names = _spots.Select(s => s.Name).ToList();
        var only = ListNavigator.OnlyMatch(key, modifiers, names);
        if (only != null && key != Keys.T) // T tests the spot, so it keeps that job
        {
            _spotIndex = only.Value;
            StartPanning();
            return true;
        }
        var moved = ListNavigator.Move(key, modifiers, names, _spotIndex);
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
                TestScoop();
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

    /// <summary>How-to hints are spoken while she is new to panning, and only if the player hasn't turned them off.</summary>
    private bool ShowHints => _settings.HintsOn && Rules.PanningLevel(_character) < 3;

    private string DescribeSpot()
    {
        var s = _spots[_spotIndex];
        return $"{s.Name}. {s.Description}";
    }

    private void StartPanning()
    {
        if (Rules.SpotClosed(_character, _spots[_spotIndex]))
        {
            _lastText = "The snowmelt has the gravel bar under water today. Try another part of the creek.";
            _speech.Speak(_lastText);
            return;
        }
        _spot = _spots[_spotIndex];
        _pansLeft = _character.SessionPansLeft > 0 && !Rules.Fresh(_character) ? _character.SessionPansLeft : Rules.PansPerSession(_character);
        _total = _finds = _events = 0;
        _levelAtStart = Rules.PanningLevel(_character);
        _phase = Phase.Panning;
        if (AutoAtStart && Rules.AutoPanUnlocked(_character)) { AutoPan(); return; }
        _lastText = ShowHints
            ? $"You wade into the creek at the {_spot.Name.ToLowerInvariant()}. You have strength for {Say.Count(_pansLeft, "pan")}. Press Enter to pan, T to test the gravel, or Escape to stop early."
            : $"{_spot.Name}. {Say.Count(_pansLeft, "pan")}.";
        _speech.LeadWith("wade-in");
        _speech.PlayBackground("creek");
        _speech.Speak(_lastText);
    }

    /// <summary>T: a free test scoop of the spot she is at, before she wades in or while she pans.</summary>
    private void TestScoop()
    {
        var (text, level) = Rules.TestPan(_character, _spots[_spotIndex], _rng);
        _lastText = text;
        var mode = _settings.ScoopFeedback;
        if (mode == ScoopFeedback.SpeechOnly || !_speech.EffectsOn) _speech.Speak(text);
        else if (mode == ScoopFeedback.SoundOnly) _speech.SoundOnly($"test-scoop-{level}", text);
        else _speech.SoundThenSpeak($"test-scoop-{level}", text);
    }

    private bool HandlePanning(Keys key)
    {
        if (key == Keys.T) { TestScoop(); return true; }
        if (key == Keys.Enter) { PanOnce(); return true; }
        if (key == Keys.A && Rules.AutoPanUnlocked(_character)) { AutoPan(); return true; }
        if (key == Keys.Escape) { Finish(stoppedEarly: true); return true; }
        return false;
    }

    private void AutoPan()
    {
        int nuggets = 0, flakes = 0, sand = 0;
        var extras = new List<string>();
        string voice = _character.Gender == Gender.Female ? "female" : "male";
        int had = _character.GoldGrains;
        while (_pansLeft > 0)
        {
            var (result, _, kind) = DoPan();
            if (kind == 2) nuggets++; else if (kind == 1) flakes++; else sand++;
            if (result.Contains(" Your poke is")) extras.Add("Your poke filled up, and some gold stayed in the creek.");
        }
        var summary = $"Your practiced hands work the pans on their own: {Say.Count(nuggets, "nugget")}, " +
                      $"{Say.Count(flakes, "flake")}, and {Say.Count(sand, "sandy pan")}.";
        summary += Rules.BagNews(_character, had);
        if (extras.Count > 0) summary += " " + extras[0];
        _lastText = summary;
        _speech.LeadWith("pan-swirl", nuggets > 0 ? "find-nugget" : flakes > 0 ? "find-flake" : "find-sand", $"{(_total > 0 ? "cheer" : "sigh")}-{voice}");
        Finish(stoppedEarly: false, autoSummary: summary);
    }

    private void PanOnce()
    {
        var (result, sounds, _) = DoPan();
        if (_pansLeft <= 0)
        {
            _lastText = result;
            _speech.LeadWith(sounds);
            Finish(stoppedEarly: false);
            return;
        }
        _lastText = $"{result} {Say.Count(_pansLeft, "pan")} left.";
        _speech.SoundsThenSpeak(sounds, _lastText);
    }

    /// <summary>One pan. Returns what happened, the sounds for it, and 0 sand, 1 flake or 2 nugget.</summary>
    private (string Result, string[] Sounds, int Kind) DoPan()
    {
        _pansLeft--;
        Rules.Tire(_character);
        // Each find lands somewhere different in the pan: to her left, straight ahead, or to her right.
        _speech.SetScenePan(_rng.Next(3) switch { 0 => -0.8f, 1 => 0f, _ => 0.8f });
        string result;
        string[] sounds;
        int kind;
        string voice = _character.Gender == Gender.Female ? "female" : "male";
        // A long dry spell is cut short: after a few empty pans in a row the next one always holds gold.
        if (_character.DryPans >= Rules.DryLimit || _rng.Next(100) < Rules.FindChance(_character, _spot))
        {
            _character.DryPans = 0;
            int grains = Rules.Grains(_character, _spot, _rng);
            bool nugget = grains >= Rules.NuggetGrains;
            _character.PanningPoints += Rules.Award(_character, nugget ? Rules.NuggetPoints : Rules.FlakePoints, _rng);
            kind = nugget ? 2 : 1;
            if (nugget) _character.PanningNuggets++;
            Rules.AddEffort(_character, 2, 1); // reading the sand well sharpens her Wits
            result = (nugget
                ? "You swirl the pan, and something heavy clinks in the bottom! "
                : "You swirl the pan and gold glints in the black sand. ") + AddGold(grains) + (nugget ? Rules.BoostNews(_character) : "");
            sounds = new[] { "pan-swirl", nugget ? "find-nugget" : "find-flake", $"cheer-{voice}" };
        }
        else
        {
            _character.DryPans++;
            _character.PanningPoints += Rules.Award(_character, Rules.SandPoints, _rng);
            kind = 0;
            result = "You swirl the pan, and find only sand and gravel.";
            sounds = new[] { "pan-swirl", "find-sand", $"sigh-{voice}" };
        }

        if (_events < CreekEvents.MaxPerSession && _rng.Next(100) < CreekEvents.ChancePercent)
        {
            _events++;
            var e = CreekEvents.Roll(_character, _rng);
            result += " " + e.Text;
            if (e.Grains > 0)
            {
                _character.PanningPoints += Rules.Award(_character, Rules.NuggetPoints, _rng);
                _character.PanningNuggets++;
                result += " " + AddGold(e.Grains) + Rules.BoostNews(_character);
            }
            if (e.Thirst != 0) _character.Thirst = Math.Clamp(_character.Thirst + e.Thirst, 0, 100);
            _pansLeft = Math.Max(0, _pansLeft + e.Pans);
        }

        if (_spot.Name == "Your claim") result += OldClaim.Panned(_character);
        _character.SessionPansLeft = _pansLeft;
        return (result, sounds, kind);
    }

    /// <summary>Adds a find to the session total, within what her poke can carry. Returns what to say.</summary>
    private string AddGold(int grains)
    {
        int room = Rules.PokeRoom(_character);
        int kept = Math.Min(grains, Math.Max(0, room));
        _total += kept;
        // Into the poke at once, so closing the game in the middle of a session never loses it.
        var find = new Rules.Haul();
        find.Add(kept);
        int before = _character.GoldGrains;
        find.ApplyTo(_character);
        if (kept > 0) _finds++;
        var text = Rules.FindText(grains) + Rules.BagNews(_character, before);
        if (kept < grains)
        {
            // What does not fit stays where she found it. She can gather it once there is room, without panning again.
            _character.LeftInCreek = Math.Min(Rules.MaxLeftInCreek, _character.LeftInCreek + (grains - kept));
            text += kept == 0
                ? " Your poke is full, so the gold stays in the creek for you to gather later."
                : $" Your poke is nearly full, so you keep {Rules.SpokenGold(kept)} and the rest stays in the creek for you to gather later.";
        }
        return text;
    }

    private void Finish(bool stoppedEarly, string? autoSummary = null)
    {
        int levelBefore = _levelAtStart;
        if (stoppedEarly && _pansLeft > 0)
        {
            // Climbing out early is only a break: the part of the day hasn't passed, and she can pan again.
            _character.SessionPansLeft = _pansLeft;
            var early = "You climb out of the creek early. " + (_total > 0
                ? $"So far you found {Rules.SpokenGold(_total)}. "
                : "You have found no gold yet. ");
            if (Rules.PanningLevel(_character) > levelBefore)
                early += $"Your panning has improved. You are now level {Rules.PanningLevel(_character)}. ";
            early += $"You still have strength for {Say.Count(_pansLeft, "more pan")} today.";
            _speech.AlsoLeadWith("wade-out");
            _onDone(early);
            return;
        }
        _character.SessionPansLeft = 0;
        var notes = Rules.EndSession(_character, _finds > 0);
        var lead = stoppedEarly ? "You climb out of the creek early. " : (autoSummary ?? _lastText) + " Your arms are tired, so you climb out of the creek. ";
        _speech.AlsoLeadWith("wade-out");
        var summary = lead + (_total > 0
            ? $"This session you found {Rules.SpokenGold(_total)}."
            : "This session you found no gold.");
        if (Rules.PanningLevel(_character) > levelBefore)
            summary += $" Your panning has improved. You are now level {Rules.PanningLevel(_character)}.";
        if (notes.Length > 0) summary += " " + notes;
        _onDone(summary);
    }
}

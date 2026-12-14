using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>One session on the rocker box: Enter washes a load, and the gold is cleaned out when she stops.</summary>
public sealed class RockerScreen : IScreen, IReadableScreen
{
    private readonly Announcer _speech;
    private readonly Character _c;
    private readonly Action<string> _onDone;
    private readonly bool _autoShare;
    private readonly bool _skimming;
    private readonly Func<string, bool> _canVoice;
    private readonly Random _rng = new();
    private int _left;
    private string _lastText = "";

    public RockerScreen(Announcer speech, Character character, bool autoShare, bool skimming, Func<string, bool> canVoice, Action<string> onDone)
    {
        _speech = speech;
        _c = character;
        _onDone = onDone;
        _autoShare = autoShare;
        _skimming = skimming;
        _canVoice = canVoice;
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    public void Enter()
    {
        _left = _c.SessionRockerLeft > 0 && !Rules.Fresh(_c) ? _c.SessionRockerLeft : Workers.Loads(_c);
        var w = Workers.Hired(_c);
        var who = w == null ? "You work the rocker box alone." : $"You and {w.Name} set to work on the rocker box.";
        _lastText = $"{who} You have strength for {Say.Count(_left, "load")}. Press Enter to wash a load, or Escape to stop and clean up.";
        _speech.PlayBackground("creek");
        _speech.Speak(_lastText);
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.Enter) { Wash(); return true; }
        if (key == Keys.Escape) { Finish(""); return true; }
        return false;
    }

    private void Wash()
    {
        int level = Rules.PanningLevel(_c);
        _left--;
        _c.SessionRockerLeft = _left;
        Rules.Tire(_c, shovel: false); // the shovel only counts when she pans
        int grains = Workers.Load(_c, _rng);
        _c.RockerGrains += grains; // kept on the character, so closing the game loses nothing
        _c.PanningPoints += grains > 0 ? Rules.FlakePoints : Rules.SandPoints;
        var text = grains > 0 ? "Something glints behind the riffles." : "Only mud and gravel this load.";
        if (Rules.PanningLevel(_c) > level) text += $" Your panning has improved. You are now level {Rules.PanningLevel(_c)}.";
        if (_left <= 0)
        {
            _speech.LeadWith("rocker");
            Finish(text + " ");
            return;
        }
        _lastText = $"{text} {Say.Count(_left, "load")} left.";
        _speech.SoundsThenSpeak(new[] { "rocker" }, _lastText);
    }

    private void Finish(string before)
    {
        bool gold = _c.RockerGrains > 0;
        int money = _c.MoneyCents;
        var voices = new List<string>();
        var clean = Workers.CleanUp(_c, _autoShare, voices, _skimming);
        if (gold) _speech.AlsoLeadWith("find-flake");
        if (_c.MoneyCents < money) _speech.AlsoLeadWith("coins");
        _speech.AlsoLeadWith(voices.Where(_canVoice).ToArray());
        if (Workers.IsTopNews(clean)) _speech.AlsoLeadWith("goal-chime");
        if (_left > 0)
        {
            _c.SessionRockerLeft = _left;
            _onDone($"{before}{clean} You still have strength for {Say.Count(_left, "more load")} today.");
            return;
        }
        _c.SessionRockerLeft = 0;
        var notes = Rules.EndSession(_c, gold);
        _onDone($"{before}{clean} Your arms are tired, so you leave the box. {notes}".Trim());
    }
}

using GoldenSprings.Characters;
using GoldenSprings.Saving;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>
/// One session of chopping at the woodlot. Enter swings the axe. Each blow that lands weakens the tree, and the sound
/// tells her how it is going. When the tree falls she cuts a log from it. A log is heavy, so her carrying limit decides how
/// many she can bring home. Dusty calls out advice the first time she hits and the first time she misses.
/// </summary>
public sealed class ChoppingScreen : IScreen, IReadableScreen
{
    private readonly Announcer _speech;
    private readonly Settings _settings;
    private readonly Character _character;
    private readonly Action<string> _onDone;
    private readonly Random _rng = new();
    private int _swingsLeft;
    private int _hitsLeft;
    private int _logs;
    private string _lastText = "";

    public ChoppingScreen(Announcer speech, Settings settings, Character character, Action<string> onDone)
    {
        _speech = speech;
        _settings = settings;
        _character = character;
        _onDone = onDone;
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    /// <summary>Chance, in percent, that a log left lying at the woodlot is gone when she comes back for it, for each log.</summary>
    public const int LeftLogLossPercent = 12;

    public void Enter()
    {
        _swingsLeft = _character.SessionChopsLeft > 0 ? _character.SessionChopsLeft : Rules.ChopSwingsPerSession(_character);
        int full = Rules.HitsPerTree(_character);
        bool returning = _character.TreeHitsLeft > 0;
        _hitsLeft = returning ? Math.Min(_character.TreeHitsLeft, full) : full;
        _speech.SetScenePan(0f);
        _speech.PlayBackground("woodlot");
        var intro = returning
            ? $"You walk back out to the tree you were working on. It still needs {Say.Count(_hitsLeft, "more blow")}. "
            : "You walk out to the woodlot and pick a tree. ";
        _lastText = intro + CollectLeftLogs() +
                    $"You have strength for {Say.Count(_swingsLeft, "swing")}. Press Enter to swing the axe, or Escape to stop.";
        _speech.Speak(_lastText);
    }

    /// <summary>
    /// Logs she had to leave behind are still lying here, unless somebody else got to them first: another woodcutter with a cart
    /// is the usual answer, and now and then high water or a beaver dragging a small one off.
    /// </summary>
    private string CollectLeftLogs()
    {
        int left = _character.LeftLogs;
        if (left <= 0) return "";
        int gone = 0;
        for (int i = 0; i < left; i++)
            if (_rng.Next(100) < LeftLogLossPercent) gone++;
        left -= gone;
        int taken = 0;
        while (left > 0 && Rules.CarriedLb(_character) + Rules.LogWeightLb <= Rules.CarryLimitLb(_character))
        {
            _character.Logs++;
            left--;
            taken++;
        }
        _character.LeftLogs = left;
        var parts = new List<string>();
        if (gone > 0)
        {
            string how = _rng.Next(3) switch
            {
                0 => "Another woodcutter must have come by with a cart.",
                1 => "Someone has been here before you.",
                _ => "High water or a beaver took it, or it was carried off.",
            };
            parts.Add($"{(gone == 1 ? "A log you left behind is gone." : $"{gone} of the logs you left behind are gone.")} {how}");
        }
        if (taken > 0) parts.Add($"You find {(taken == 1 ? "the log" : $"{taken} logs")} you left behind and take {(taken == 1 ? "it" : "them")} with you.");
        if (left > 0) parts.Add($"{Say.Count(left, "log")} you left behind still lie here. You can't carry {(left == 1 ? "it" : "them")} yet.");
        return parts.Count == 0 ? "" : string.Join(" ", parts) + " ";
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
        var sounds = new List<string>();
        string text;
        string coachId = "";
        string coachLine = "";
        bool full = false;

        if (_rng.Next(100) < Rules.ChopChance(_character))
        {
            sounds.Add("axe-hit");
            _character.WoodcuttingPoints++;
            _hitsLeft--;
            if (_hitsLeft <= 0)
            {
                string direction = Rules.Directions[_rng.Next(Rules.Directions.Length)];
                sounds.Add("tree-creak");
                sounds.Add(_character.Gender == Gender.Female ? "timber-female" : "timber-male");
                sounds.Add("tree-fall");
                text = $"The tree creaks, leans, and you shout, Timber! It falls to the {direction}.";
                if (Rules.CarriedLb(_character) + Rules.LogWeightLb <= Rules.CarryLimitLb(_character))
                {
                    _character.Logs++;
                    _logs++;
                    Rules.AddEffort(_character, 0, 2);
                    text += " You cut a good log from it.";
                }
                else
                {
                    _character.LeftLogs = Math.Min(_character.LeftLogs + 1, 6);
                    text += " You cut a log, but you can't carry any more, so you leave it lying here. You can come back for it.";
                    full = true;
                }
                _hitsLeft = Rules.HitsPerTree(_character);
            }
            else
            {
                if (_hitsLeft * 2 > Rules.HitsPerTree(_character))
                {
                    sounds.Add("tree-shudder");
                    text = "The axe bites deep and the tree shudders.";
                }
                else if (_hitsLeft > 1)
                {
                    sounds.Add("wood-groan");
                    sounds.Add("chips-fly");
                    text = "The wood groans and chips fly.";
                }
                else
                {
                    sounds.Add("tree-creak");
                    text = "The tree creaks and leans. One more should do it.";
                }
            }
            if (!_character.Heard.Contains("dusty-axe-hit"))
            {
                coachId = "dusty-axe-hit";
                coachLine = VoiceLines.DustyAxeHit;
            }
        }
        else
        {
            sounds.Add("axe-miss");
            text = "The axe swings through the air and misses.";
            if (!_character.Heard.Contains("dusty-axe-miss"))
            {
                coachId = "dusty-axe-miss";
                coachLine = VoiceLines.DustyAxeMiss;
            }
        }

        bool done = _swingsLeft <= 0 || full;
        if (!done) text += $" {Say.Count(_swingsLeft, "swing")} left.";
        _lastText = text;

        // A tree she has started stays standing, with the work already done on it, until she comes back.
        _character.TreeHitsLeft = _hitsLeft >= Rules.HitsPerTree(_character) ? 0 : _hitsLeft;
        if (coachId != "")
        {
            _character.Heard.Add(coachId);
            var file = VoiceLines.FileFor(coachLine);
            if (_settings.CharacterVoices && file != null && _speech.EffectsOn && _speech.HasSound(file))
            {
                sounds.Add(file);
                _speech.Note(coachLine);
            }
            else
            {
                _lastText = $"{text} Dusty calls over: {coachLine}";
                text = _lastText;
            }
        }

        if (done)
        {
            _speech.LeadWith(sounds.ToArray());
            Finish(alreadyHeard: false);
            return;
        }
        _speech.SoundsThenSpeak(sounds.ToArray(), text);
    }

    private void Finish(bool alreadyHeard)
    {
        // Pressing Escape must not say the last swing again.
        var lead = alreadyHeard ? "" : _lastText + " ";
        var cut = _logs > 0
            ? $"you cut {Say.Count(_logs, "log")}. You carry {Say.Count(_character.Logs, "log")} in all. {(_character.Knows(Place.Sawmill) ? "Tom Ashby at the sawmill buys logs." : "Dusty might know who buys logs.")}"
            : "you cut no logs.";
        if (_swingsLeft > 0)
        {
            // Leaving early is only a break: the part of the day hasn't passed.
            _character.SessionChopsLeft = _swingsLeft;
            _onDone($"{lead}You shoulder the axe and head back to town. So far {cut} You still have strength for {Say.Count(_swingsLeft, "more swing")} before the day moves on.");
            return;
        }
        _character.SessionChopsLeft = 0;
        var notes = Rules.EndSession(_character, _logs > 0);
        var summary = $"{lead}You shoulder the axe and head back to town. This session {cut}";
        if (notes.Length > 0) summary += " " + notes;
        _onDone(summary);
    }
}

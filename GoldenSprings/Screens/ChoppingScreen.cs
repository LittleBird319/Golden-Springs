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

    public void Enter()
    {
        _swingsLeft = Rules.ChopSwingsPerSession(_character);
        _hitsLeft = Rules.HitsPerTree(_character);
        _speech.SetScenePan(0f);
        _speech.PlayBackground("woodlot");
        _lastText = $"You walk out to the woodlot and pick a tree. You have strength for {Say.Count(_swingsLeft, "swing")}. " +
                    "Press Enter to swing the axe, or Escape to stop.";
        _speech.Speak(_lastText);
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.Enter) { Swing(); return true; }
        if (key == Keys.Escape) { Finish(); return true; }
        return false;
    }

    private void Swing()
    {
        _swingsLeft--;
        Rules.TireSwing(_character);
        string sound;
        string text;
        string coachId = "";
        string coachLine = "";
        bool full = false;

        if (_rng.Next(100) < Rules.ChopChance(_character))
        {
            sound = "axe-hit";
            _character.WoodcuttingPoints++;
            _hitsLeft--;
            if (_hitsLeft <= 0)
            {
                string direction = Rules.Directions[_rng.Next(Rules.Directions.Length)];
                text = $"Timber! The tree falls to the {direction}.";
                if (Rules.CarriedLb(_character) + Rules.LogWeightLb <= Rules.CarryLimitLb(_character))
                {
                    _character.Logs++;
                    _logs++;
                    Rules.AddEffort(_character, 0, 2);
                    text += " You cut a good log from it.";
                }
                else
                {
                    text += " You cut a log, but you can't carry any more, so you leave it.";
                    full = true;
                }
                _hitsLeft = Rules.HitsPerTree(_character);
            }
            else
            {
                text = _hitsLeft * 2 > Rules.HitsPerTree(_character)
                    ? "The axe bites deep and the tree shudders."
                    : _hitsLeft > 1 ? "The wood groans and chips fly." : "The tree creaks and leans. One more should do it.";
            }
            if (!_character.Heard.Contains("dusty-axe-hit"))
            {
                coachId = "dusty-axe-hit";
                coachLine = VoiceLines.DustyAxeHit;
            }
        }
        else
        {
            sound = "axe-miss";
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

        var sounds = new List<string> { sound };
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
            Finish();
            return;
        }
        _speech.SoundsThenSpeak(sounds.ToArray(), text);
    }

    private void Finish()
    {
        var notes = Rules.EndSession(_character, _logs > 0);
        var summary = $"{_lastText} You shoulder the axe and head back to town. " +
                      (_logs > 0 ? $"This session you cut {Say.Count(_logs, "log")}. You carry {Say.Count(_character.Logs, "log")} in all. {(_character.Knows(Place.Sawmill) ? "Tom Ashby at the sawmill buys logs." : "Dusty might know who buys logs.")}" : "This session you cut no logs.");
        if (notes.Length > 0) summary += " " + notes;
        _onDone(summary);
    }
}

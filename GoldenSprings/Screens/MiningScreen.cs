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
    private int _points;
    private string _lastText = "";

    public MiningScreen(Announcer speech, Character character, Action<string> onDone)
    {
        _speech = speech;
        _character = character;
        _onDone = onDone;
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    /// <summary>Set when she pressed A on the street: she goes straight to the rock face and does all her swings.</summary>
    public bool AutoAtStart { get; init; }

    public void Enter()
    {
        _swingsLeft = _character.SessionMineSwingsLeft > 0 && !Rules.Fresh(_character) ? _character.SessionMineSwingsLeft : Rules.SwingsPerSession(_character);
        _speech.SetScenePan(0f);
        _speech.PlayBackground("rockface");
        _lastText = $"You climb to the rock face and set your feet. You have strength for {Say.Count(_swingsLeft, "swing")}. Press Enter to swing the pick, or Escape to stop." +
                    (Rules.AutoMineUnlocked(_character) ? " Press A to do all your swings at once." : "");
        if (AutoAtStart && Rules.AutoMineUnlocked(_character)) { AutoMine(); return; }
        _speech.Speak(_lastText);
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.Enter) { Swing(); return true; }
        if (key == Keys.A && Rules.AutoMineUnlocked(_character)) { AutoMine(); return true; }
        if (key == Keys.Escape) { Finish(alreadyHeard: true); return true; }
        return false;
    }

    private void Swing()
    {
        int level = Rules.MiningSkillLevel(_character);
        var (sound, text) = Strike();
        var sounds = new List<string> { "pick-hit" };
        if (sound.Length > 0) sounds.Add(sound);
        if (Rules.MiningSkillLevel(_character) > level)
        {
            text += $" You reach mining level {Rules.MiningSkillLevel(_character)}." + Rules.SkillBoostNews(Rules.MiningSkillLevel(_character), "auto mine");
            sounds.Add("goal-chime");
        }
        if (Done)
        {
            _lastText = text;
            _speech.LeadWith(sounds.ToArray());
            Finish(alreadyHeard: false);
            return;
        }
        _lastText = $"{text} {Say.Count(_swingsLeft, "swing")} left.";
        _speech.SoundsThenSpeak(sounds.ToArray(), _lastText);
    }

    private bool Done => _swingsLeft <= 0 || Rules.PokeRoom(_character) <= 0;

    /// <summary>All her remaining swings at once, told as one short report.</summary>
    private void AutoMine()
    {
        int strikes = _character.GoldStrikes, total = _total, points = _points, level = Rules.MiningSkillLevel(_character), waiting = _character.LeftInRock;
        int had = _character.GoldGrains;
        while (!Done) Strike();
        _lastText = $"Your practiced arms work on their own. You strike gold {Say.Count(_character.GoldStrikes - strikes, "time")}, " +
                    $"take {Rules.SpokenGold(_total - total)}, and earn {Say.Count(_points - points, "point")}.";
        _lastText += Rules.BagNews(_character, had);
        if (_character.LeftInRock > waiting) _lastText += " Your poke is full, so some gold waits at the rock face for you to gather later.";
        if (Rules.MiningSkillLevel(_character) > level) _lastText += $" You reach mining level {Rules.MiningSkillLevel(_character)}." + Rules.SkillBoostNews(Rules.MiningSkillLevel(_character), "auto mine");
        _speech.LeadWith(_total > total ? new[] { "pick-hit", "find-nugget" } : new[] { "pick-hit" });
        Finish(alreadyHeard: false);
    }

    private (string Sound, string Text) Strike()
    {
        _swingsLeft--;
        _character.SessionMineSwingsLeft = _swingsLeft;
        Rules.TireSwing(_character);
        if (_rng.Next(100) >= Rules.SwingChance(_character))
        {
            Gain(1);
            return ("", "The pick rings off plain rock. Nothing here.");
        }
        int grains = Rules.SwingGrains(_character, _rng);
        int kept = Math.Min(grains, Math.Max(0, Rules.PokeRoom(_character)));
        _total += kept;
        _character.LeftInRock = Math.Min(Rules.MaxLeftInCreek, _character.LeftInRock + (grains - kept));
        var find = new Rules.Haul();
        find.Add(kept);
        int before = _character.GoldGrains;
        find.ApplyTo(_character);
        Rules.AddEffort(_character, 2, 2);
        Gain(2);
        _character.GoldStrikes++;
        var text = $"The rock splits and gold shows in the seam. You pry loose {(Rules.KindOfFind(grains) == "nugget" ? $"a nugget of {Say.Count(grains, "grain")}" : Rules.SpokenGold(grains))}.";
        text += Rules.BagNews(_character, before);
        if (kept < grains) text += kept == 0 ? " Your poke is full, so the rest stays in the rock." : $" Your poke is nearly full, so you keep {Rules.SpokenGold(kept)}.";
        return ("find-nugget", text);
    }

    private void Gain(int points)
    {
        _character.MiningPoints += points;
        _points += points;
    }

    private void Finish(bool alreadyHeard)
    {
        var lead = alreadyHeard ? "" : _lastText + " ";
        var earned = $" You earned {Say.Count(_points, "mining point")}.";
        if (_swingsLeft > 0)
        {
            _character.SessionMineSwingsLeft = _swingsLeft;
            var so = _total > 0 ? $"So far you took {Rules.SpokenGold(_total)} from the rock." : "So far you took no gold from the rock.";
            _onDone($"{lead}You come down from the rock face. {so}{earned} You still have strength for {Say.Count(_swingsLeft, "more swing")} today.");
            return;
        }
        _character.SessionMineSwingsLeft = 0;
        var notes = Rules.EndSession(_character, _total > 0);
        var summary = $"{lead}You come down from the rock face. " +
                      (_total > 0 ? $"This session you took {Rules.SpokenGold(_total)} from the rock." : "This session you took no gold from the rock.") + earned;
        if (notes.Length > 0) summary += " " + notes;
        _onDone(summary);
    }
}

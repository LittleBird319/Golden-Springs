using GoldenSprings.Characters;
using GoldenSprings.Saving;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>
/// Walks the player through name, gender and stats. Stats come from rolls (up to five, any can be picked)
/// or from an even point split, and P switches to the split at any time. Escape goes back one step
/// without losing what was already rolled.
/// </summary>
public sealed class CharacterCreationScreen : IScreen, IReadableScreen
{
    private enum Step { Name, Gender, StatMethod, StatRolls, Confirm }

    private const int EvenSplitPool = 20;

    private readonly Announcer _announcer;
    private readonly Settings _settings;
    private readonly Action<Character> _onFinished;
    private readonly Action _onBackToMenu;
    private readonly Random _rng = new();
    private readonly Character _character = new();
    private readonly List<Stats> _rolls = new();
    private Step _step;
    private string _name = "";
    private int _pickedRoll;
    private readonly Character? _restarting;

    /// <param name="restarting">When a character is being started over, her name and gender stay and the player rolls her stats again.</param>
    public CharacterCreationScreen(Announcer announcer, Settings settings, Action<Character> onFinished, Action onBackToMenu, Character? restarting = null)
    {
        _restarting = restarting;
        _announcer = announcer;
        _settings = settings;
        _onFinished = onFinished;
        _onBackToMenu = onBackToMenu;
    }

    /// <summary>While typing the name, Ctrl+R shows it, handy for checking the spelling.</summary>
    public string? ReadableText => _step == Step.Name ? $"Name so far: {_name}" : null;

    public void Enter()
    {
        if (_restarting != null)
        {
            _character.Name = _restarting.Name;
            _character.Gender = _restarting.Gender;
            _name = _restarting.Name;
            _rolls.Clear();
            _step = Step.StatMethod;
            _announcer.Speak($"Starting {_character.Name} over. {(_character.Gender == Gender.Female ? "Her" : "His")} stats are back at zero. {MethodPrompt()}");
            return;
        }
        _step = Step.Name;
        _name = "";
        _rolls.Clear();
        _announcer.Speak("Create your character. Type a name, then press Enter. Control plus R shows the name in a window. Escape goes back to the main menu.");
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.Escape)
        {
            GoBack();
            return true;
        }
        return _step switch
        {
            Step.Name => HandleName(key),
            Step.Gender => HandleGender(key),
            Step.StatMethod => HandleMethod(key),
            Step.StatRolls => HandleRolls(key),
            Step.Confirm => HandleConfirm(key),
            _ => false,
        };
    }

    /// <summary>Called by the window for printable characters while the name is being typed.</summary>
    public void TypeCharacter(char c)
    {
        if (_step != Step.Name || char.IsControl(c)) return;
        _name += c;
        if (_settings.KeyboardEcho) _announcer.Speak(c.ToString());
    }

    private void GoBack()
    {
        switch (_step)
        {
            case Step.Name:
                _onBackToMenu();
                break;
            case Step.Gender:
                _step = Step.Name;
                _announcer.Speak(_name.Length == 0
                    ? "Name. Type a name, then press Enter."
                    : $"Name. It is {_name}. Keep typing or press Backspace to change it, then press Enter.");
                break;
            case Step.StatMethod when _restarting != null:
                _onBackToMenu();
                break;
            case Step.StatMethod:
                _step = Step.Gender;
                _announcer.Speak("Press F for female or M for male.");
                break;
            case Step.StatRolls:
            case Step.Confirm:
                _step = Step.StatMethod;
                _announcer.Speak(MethodPrompt());
                break;
        }
    }

    private bool HandleName(Keys key)
    {
        if (key == Keys.Back)
        {
            // Always say what happened. With keyboard echo off, a silent Backspace sounded like it did nothing.
            if (_name.Length == 0)
            {
                _announcer.Speak("The name is empty. Type a name, then press Enter.");
                return true;
            }
            char removed = _name[^1];
            _name = _name[..^1];
            _announcer.Speak($"{(removed == ' ' ? "space" : removed.ToString())} deleted");
            return true;
        }
        if (key == Keys.Enter)
        {
            if (string.IsNullOrWhiteSpace(_name))
            {
                _announcer.Speak("Please type a name first.");
                return true;
            }
            if (SaveStore.Exists(_name.Trim()))
            {
                _announcer.Speak($"You already have a character named {_name.Trim()}. Press Backspace and type a different name, or press Escape and delete or reset that character from the main menu.");
                return true;
            }
            _character.Name = _name.Trim();
            _step = Step.Gender;
            _announcer.Speak($"{_character.Name}. Press F for female or M for male. Escape goes back.");
            return true;
        }
        return false;
    }

    private bool HandleGender(Keys key)
    {
        if (key != Keys.F && key != Keys.M) return false;
        _character.Gender = key == Keys.F ? Gender.Female : Gender.Male;
        _step = Step.StatMethod;
        _announcer.Speak($"{_character.Gender}. {MethodPrompt()}");
        return true;
    }

    private string MethodPrompt()
    {
        int left = StatRoller.MaxRolls - _rolls.Count;
        string rolls = _rolls.Count == 0
            ? "Press R to roll your stats, up to five times"
            : $"Press R to roll again, {Say.Count(left, "roll")} left, or L to look back at your rolls";
        return $"{rolls}, or P for an even split of points. Escape goes back.";
    }

    private bool HandleMethod(Keys key)
    {
        switch (key)
        {
            case Keys.P:
                TakeEvenSplit();
                return true;
            case Keys.R:
                _step = Step.StatRolls;
                RollOrExplain();
                return true;
            case Keys.L when _rolls.Count > 0:
                _step = Step.StatRolls;
                _announcer.Speak($"{DescribeRoll(_pickedRoll)}. {RollKeys()}");
                return true;
        }
        return false;
    }

    private bool HandleRolls(Keys key)
    {
        switch (key)
        {
            case Keys.R:
                RollOrExplain();
                return true;
            case Keys.P:
                TakeEvenSplit();
                return true;
            case Keys.Left:
            case Keys.Right:
                _pickedRoll = (_pickedRoll + (key == Keys.Right ? 1 : -1) + _rolls.Count) % _rolls.Count;
                _announcer.Speak(DescribeRoll(_pickedRoll));
                return true;
            case Keys.Enter:
                _character.Stats = _rolls[_pickedRoll].Clone();
                _step = Step.Confirm;
                _announcer.Speak($"Keeping {DescribeRoll(_pickedRoll)}. Press Enter to finish, or Escape to go back.");
                return true;
        }
        return false;
    }

    private bool HandleConfirm(Keys key)
    {
        if (key != Keys.Enter) return false;
        _onFinished(_character);
        return true;
    }

    private void RollOrExplain()
    {
        if (_rolls.Count >= StatRoller.MaxRolls)
        {
            _announcer.Speak($"That was your last roll. {RollKeys()}");
            return;
        }
        _rolls.Add(StatRoller.Roll(_rng));
        _pickedRoll = _rolls.Count - 1;
        _announcer.SoundThenSpeak("dice-roll", $"{DescribeRoll(_pickedRoll)}. {RollKeys()}");
    }

    private string RollKeys()
    {
        int left = StatRoller.MaxRolls - _rolls.Count;
        string again = left > 0 ? $"R rolls again, {left} left. " : "No rolls left. ";
        return $"{again}Left and Right review your rolls, Enter keeps this one, P takes an even split instead, Escape goes back.";
    }

    private void TakeEvenSplit()
    {
        _character.Stats = StatRoller.EvenSplit(EvenSplitPool);
        _step = Step.Confirm;
        var parts = Stats.Names.Select((n, i) => $"{n} {_character.Stats.Values[i]}");
        _announcer.SoundThenSpeak("scale-settle",
            $"Even split: {string.Join(", ", parts)}. Press Enter to finish, or Escape to go back.");
    }

    private string DescribeRoll(int index)
    {
        var s = _rolls[index];
        var parts = Stats.Names.Select((n, i) => $"{n} {s.Values[i]}");
        return $"Roll {index + 1}: {string.Join(", ", parts)}";
    }
}

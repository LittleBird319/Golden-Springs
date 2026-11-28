using GoldenSprings.Characters;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>
/// Walks the player through name, gender and stats. Stats come from rolls (up to five, any can be picked)
/// or from an even point split. Typing the name is done with the keyboard; Enter confirms each step.
/// </summary>
public sealed class CharacterCreationScreen : IScreen
{
    private enum Step { Name, Gender, StatMethod, StatRolls, Done }

    private readonly ISpeech _speech;
    private readonly Action<Character> _onFinished;
    private readonly Random _rng = new();
    private readonly Character _character = new();
    private readonly List<Stats> _rolls = new();
    private Step _step;
    private string _name = "";
    private int _pickedRoll;

    public CharacterCreationScreen(ISpeech speech, Action<Character> onFinished)
    {
        _speech = speech;
        _onFinished = onFinished;
    }

    public void Enter()
    {
        _step = Step.Name;
        _name = "";
        _rolls.Clear();
        _speech.Speak("Create your character. Type a name, then press Enter.");
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        switch (_step)
        {
            case Step.Name: return HandleName(key, modifiers);
            case Step.Gender: return HandleGender(key);
            case Step.StatMethod: return HandleMethod(key);
            case Step.StatRolls: return HandleRolls(key);
        }
        return false;
    }

    /// <summary>Called by the window for printable characters while the name is being typed.</summary>
    public void TypeCharacter(char c)
    {
        if (_step != Step.Name || char.IsControl(c)) return;
        _name += c;
        _speech.Speak(c.ToString());
    }

    private bool HandleName(Keys key, Keys modifiers)
    {
        if (key == Keys.Back && _name.Length > 0)
        {
            char removed = _name[^1];
            _name = _name[..^1];
            _speech.Speak($"{removed} deleted");
            return true;
        }
        if (key == Keys.Enter)
        {
            if (string.IsNullOrWhiteSpace(_name))
            {
                _speech.Speak("Please type a name first.");
                return true;
            }
            _character.Name = _name.Trim();
            _step = Step.Gender;
            _speech.Speak($"{_character.Name}. Press F for female or M for male.");
            return true;
        }
        if (key == Keys.F1)
        {
            _speech.Speak(_name.Length == 0 ? "The name is empty." : $"The name so far is {_name}.");
            return true;
        }
        return false;
    }

    private bool HandleGender(Keys key)
    {
        if (key != Keys.F && key != Keys.M) return false;
        _character.Gender = key == Keys.F ? Gender.Female : Gender.Male;
        _step = Step.StatMethod;
        _speech.Speak($"{_character.Gender}. Press R to roll your stats, up to five times, or P for an even split of points.");
        return true;
    }

    private bool HandleMethod(Keys key)
    {
        if (key == Keys.P)
        {
            _character.Stats = StatRoller.EvenSplit(20);
            Finish();
            return true;
        }
        if (key == Keys.R)
        {
            _step = Step.StatRolls;
            RollOnce();
            return true;
        }
        return false;
    }

    private bool HandleRolls(Keys key)
    {
        if (key == Keys.R)
        {
            if (_rolls.Count >= StatRoller.MaxRolls)
                _speech.Speak("That was your last roll. Use Left and Right to hear your rolls, Enter to keep one.");
            else
                RollOnce();
            return true;
        }
        if (key == Keys.Left || key == Keys.Right)
        {
            _pickedRoll = (_pickedRoll + (key == Keys.Right ? 1 : -1) + _rolls.Count) % _rolls.Count;
            _speech.Speak(DescribeRoll(_pickedRoll));
            return true;
        }
        if (key == Keys.Enter)
        {
            _character.Stats = _rolls[_pickedRoll].Clone();
            Finish();
            return true;
        }
        return false;
    }

    private void RollOnce()
    {
        _rolls.Add(StatRoller.Roll(_rng));
        _pickedRoll = _rolls.Count - 1;
        int left = StatRoller.MaxRolls - _rolls.Count;
        _speech.Speak($"{DescribeRoll(_pickedRoll)}. {left} rolls left. R rolls again, Left and Right review, Enter keeps this one.");
    }

    private string DescribeRoll(int index)
    {
        var s = _rolls[index];
        var parts = Stats.Names.Select((n, i) => $"{n} {s.Values[i]}");
        return $"Roll {index + 1}: {string.Join(", ", parts)}";
    }

    private void Finish()
    {
        _step = Step.Done;
        _speech.Speak("Your character is ready.");
        _onFinished(_character);
    }
}

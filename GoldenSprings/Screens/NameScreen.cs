using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>A screen the player types into. The window sends it every printable character.</summary>
public interface ITextEntry
{
    void TypeCharacter(char c);
}

/// <summary>Typing a short name: Enter keeps it, Backspace rubs out a letter, Escape leaves things as they were.</summary>
public sealed class NameScreen : IScreen, ITextEntry
{
    private const int MaxLength = 30;
    private readonly ISpeech _speech;
    private readonly string _prompt;
    private readonly bool _echo;
    private readonly Action<string> _onDone;
    private readonly Action _onCancel;
    private string _name = "";

    public NameScreen(ISpeech speech, string prompt, bool echo, Action<string> onDone, Action onCancel)
    {
        _speech = speech;
        _prompt = prompt;
        _echo = echo;
        _onDone = onDone;
        _onCancel = onCancel;
    }

    public void Enter() => _speech.Speak(_prompt);

    public void TypeCharacter(char c)
    {
        if (char.IsControl(c) || _name.Length >= MaxLength) return;
        _name += c;
        if (_echo) _speech.Speak(c.ToString());
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        switch (key)
        {
            case Keys.Enter:
                _onDone(_name.Trim());
                return true;
            case Keys.Escape:
                _onCancel();
                return true;
            case Keys.Back:
                if (_name.Length == 0) return true;
                var gone = _name[^1];
                _name = _name[..^1];
                _speech.Speak(gone == ' ' ? "space" : gone.ToString());
                return true;
        }
        return false;
    }
}

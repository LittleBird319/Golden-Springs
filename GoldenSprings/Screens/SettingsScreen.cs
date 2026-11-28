using GoldenSprings.Saving;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>Up/Down to move, Enter (or Space) to change a setting, Escape to go back.</summary>
public sealed class SettingsScreen : IScreen
{
    private readonly ISpeech _speech;
    private readonly Settings _settings;
    private readonly Action _onBack;
    private readonly List<(string Name, Func<string> Value, Action Change)> _items;
    private int _index;

    public SettingsScreen(ISpeech speech, Settings settings, SpeechRouter router, Action onBack)
    {
        _speech = speech;
        _settings = settings;
        _onBack = onBack;
        _items = new()
        {
            ("Keyboard echo when typing",
                () => _settings.KeyboardEcho ? "on" : "off",
                () => _settings.KeyboardEcho = !_settings.KeyboardEcho),
            ("Speech output",
                router.Describe,
                () => _settings.SpeechOutput = (SpeechOutput)(((int)_settings.SpeechOutput + 1) % 3)),
        };
    }

    public void Enter()
    {
        _index = 0;
        _speech.Speak($"Settings. {Describe()}. Enter changes a setting. Escape goes back.");
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        switch (key)
        {
            case Keys.Down:
                _index = (_index + 1) % _items.Count;
                _speech.Speak(Describe());
                return true;
            case Keys.Up:
                _index = (_index - 1 + _items.Count) % _items.Count;
                _speech.Speak(Describe());
                return true;
            case Keys.Enter:
            case Keys.Space:
                _items[_index].Change();
                _settings.Save();
                _speech.Speak(Describe());
                return true;
            case Keys.Escape:
                _onBack();
                return true;
        }
        return false;
    }

    private string Describe() =>
        $"{_items[_index].Name}, {_items[_index].Value()}, {_index + 1} of {_items.Count}";
}

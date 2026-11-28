using GoldenSprings.Saving;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>Up/Down to move, Enter (or Space) to switch a setting, Escape to go back.</summary>
public sealed class SettingsScreen : IScreen
{
    private readonly ISpeech _speech;
    private readonly Settings _settings;
    private readonly Action _onBack;
    private readonly List<(string Name, Func<bool> Get, Action<bool> Set)> _items;
    private int _index;

    public SettingsScreen(ISpeech speech, Settings settings, Action onBack)
    {
        _speech = speech;
        _settings = settings;
        _onBack = onBack;
        _items = new()
        {
            ("Keyboard echo when typing", () => _settings.KeyboardEcho, v => _settings.KeyboardEcho = v),
        };
    }

    public void Enter()
    {
        _index = 0;
        _speech.Speak($"Settings. {Describe()}. Enter switches a setting. Escape goes back.");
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
                var item = _items[_index];
                item.Set(!item.Get());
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
        $"{_items[_index].Name}, {(_items[_index].Get() ? "on" : "off")}, {_index + 1} of {_items.Count}";
}

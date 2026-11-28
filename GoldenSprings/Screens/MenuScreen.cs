using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>A list the player moves through with Up/Down and chooses with Enter.</summary>
public class MenuScreen : IScreen
{
    private readonly ISpeech _speech;
    private readonly string _title;
    private readonly List<(string Label, Action OnChoose)> _items;
    private readonly Action? _onBack;
    private int _index;

    /// <param name="onBack">Run when the player presses Escape. Leave null on the top menu.</param>
    public MenuScreen(ISpeech speech, string title, List<(string Label, Action OnChoose)> items, Action? onBack = null)
    {
        _speech = speech;
        _title = title;
        _items = items;
        _onBack = onBack;
    }

    public void Enter()
    {
        _index = 0;
        _speech.Speak($"{_title}. {Describe()}");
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
                _items[_index].OnChoose();
                return true;
            case Keys.Escape when _onBack != null:
                _onBack();
                return true;
        }
        return false;
    }

    private string Describe() => $"{_items[_index].Label}, {_index + 1} of {_items.Count}";
}

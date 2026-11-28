using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>A list the player moves through with Up/Down and chooses with Enter.</summary>
public class MenuScreen : IScreen
{
    private readonly ISpeech _speech;
    private readonly string _title;
    private readonly List<(string Label, Action OnChoose)> _items;
    private int _index;

    public MenuScreen(ISpeech speech, string title, List<(string Label, Action OnChoose)> items)
    {
        _speech = speech;
        _title = title;
        _items = items;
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
        }
        return false;
    }

    private string Describe() => $"{_items[_index].Label}, {_index + 1} of {_items.Count}";
}

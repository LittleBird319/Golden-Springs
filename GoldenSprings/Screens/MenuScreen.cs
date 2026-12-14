using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>A list the player moves through with Up/Down and chooses with Enter.</summary>
public class MenuScreen : IScreen, IReadableScreen, ILetterList
{
    private readonly ISpeech _speech;
    private readonly string _title;
    private readonly List<(string Label, Action OnChoose)> _items;
    private readonly Action? _onBack;
    private readonly bool _instantLetters;
    private int _index;

    /// <param name="onBack">Run when the player presses Escape. Leave null on the top menu.</param>
    /// <param name="instantLetters">A letter that starts only one item chooses it at once. Turned off where a slip would matter.</param>
    public MenuScreen(ISpeech speech, string title, List<(string Label, Action OnChoose)> items, Action? onBack = null, bool instantLetters = true)
    {
        _instantLetters = instantLetters;
        _speech = speech;
        _title = title;
        _items = items;
        _onBack = onBack;
    }

    /// <summary>True where P is a choice of its own (a chest's "Put things in"), so it doesn't pause there.</summary>
    public bool KeepsP { get; init; }

    public bool HasItemFor(Keys key) => ListNavigator.StartsAny(key, _items.Select(i => i.Label));

    public void Enter()
    {
        _index = 0;
        _speech.Browse($"{_title.TrimEnd('.')}. {Describe()}");
    }

    public string? ReadableText =>
        _title + "\n\n" + string.Join("\n", _items.Select((item, i) => $"{i + 1}. {item.Label}"));

    public bool HandleKey(Keys key, Keys modifiers)
    {
        var labels = _items.Select(i => i.Label).ToList();
        if (_instantLetters)
        {
            var only = ListNavigator.OnlyMatch(key, modifiers, labels);
            // Quitting stays behind Enter, so a stray Q never closes the game.
            if (only != null && !labels[only.Value].StartsWith("Quit"))
            {
                _index = only.Value;
                _items[_index].OnChoose();
                return true;
            }
        }
        var moved = ListNavigator.Move(key, modifiers, labels, _index);
        if (moved != null)
        {
            _index = moved.Value;
            _speech.Browse(Describe());
            return true;
        }

        switch (key)
        {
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

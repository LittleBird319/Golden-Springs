using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>The places Becky knows about, nearest first. Up and Down to browse, Enter to hear more, Escape to go back.</summary>
public sealed class MapScreen : IScreen, IReadableScreen, ILetterList
{
    private readonly ISpeech _speech;
    private readonly List<Place> _places;
    private readonly Action _onBack;
    private int _index;

    public MapScreen(ISpeech speech, Character character, Action onBack)
    {
        _speech = speech;
        _onBack = onBack;
        _places = Place.All.Where(p => character.Knows(p.Id)).OrderBy(p => p.WalkSeconds).ToList();
    }

    public string? ReadableText =>
        "Places you know\n\n" + string.Join("\n", _places.Select(p => $"{p.Name}, {p.SpokenDistance}. {p.Description}"));

    public bool HasItemFor(Keys key) => ListNavigator.StartsAny(key, _places.Select(p => p.Name));

    public void Enter()
    {
        _index = 0;
        _speech.Speak($"Places you know, nearest first. Use Up and Down, Home and End, or the first letter. Escape goes back. {Describe()}");
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        var moved = ListNavigator.Move(key, modifiers, _places.Select(p => p.Name).ToList(), _index);
        if (moved != null)
        {
            _index = moved.Value;
            _speech.Browse(Describe());
            return true;
        }
        switch (key)
        {
            case Keys.Enter:
                _speech.Speak(_places[_index].Description);
                return true;
            case Keys.Escape:
                _onBack();
                return true;
        }
        return false;
    }

    private string Describe() =>
        $"{_places[_index].Name}, {_places[_index].SpokenDistance}, {_index + 1} of {_places.Count}";
}

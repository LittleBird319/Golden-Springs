using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>The places Becky knows about, nearest first. Up and Down to browse, Enter to walk there, Escape to go back.</summary>
public sealed class MapScreen : IScreen, IReadableScreen, ILetterList
{
    private readonly ISpeech _speech;
    private readonly List<Place> _places;
    private readonly Action _onBack;
    private readonly Action<Street.Spot> _onGo;
    private readonly int _x, _y;
    private readonly bool _hasCabin;
    private int _index;

    public MapScreen(ISpeech speech, Character character, Action<Street.Spot> onGo, Action onBack)
    {
        _speech = speech;
        _onBack = onBack;
        _onGo = onGo;
        _hasCabin = character.HasCabin;
        _x = character.StreetX;
        _y = character.StreetY;
        _places = Place.All.Where(p => character.Knows(p.Id)).OrderBy(Steps).ToList();
    }

    private int Steps(Place p) => Street.StepsTo(_x, _y, Street.At(p.Id));

    private string Distance(Place p) => Steps(p) == 0 ? "right here" : $"{Say.Count(Steps(p), "step")} away";

    private string Called(Place p) => p.Id == Place.Cabin && _hasCabin ? "Your cabin" : p.Name;

    public string? ReadableText =>
        "Places you know\n\n" + string.Join("\n", _places.Select(p => $"{Called(p)}, {Distance(p)}. {p.Description}"));

    public bool HasItemFor(Keys key) => ListNavigator.StartsAny(key, _places.Select(Called));

    public void Enter()
    {
        _index = 0;
        _speech.Speak($"Places you know, nearest first. Use Up and Down, Home and End, or the first letter. Enter walks you there. Escape goes back. {Describe()}");
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        var moved = ListNavigator.Move(key, modifiers, _places.Select(Called).ToList(), _index);
        if (moved != null)
        {
            _index = moved.Value;
            _speech.Browse(Describe());
            return true;
        }
        switch (key)
        {
            case Keys.Enter:
                _onGo(Street.At(_places[_index].Id));
                return true;
            case Keys.Escape:
                _onBack();
                return true;
        }
        return false;
    }

    private string Describe() =>
        $"{Called(_places[_index])}, {Distance(_places[_index])}, {_index + 1} of {_places.Count}";
}

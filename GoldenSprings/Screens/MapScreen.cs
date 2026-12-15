using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>The places Becky knows about, nearest first. Up and Down to browse, Enter to walk there, Escape to go back.</summary>
public sealed class MapScreen : IScreen, IReadableScreen, ILetterList
{
    private readonly ISpeech _speech;
    private sealed record Entry(Street.Spot Spot, string Name, string Description);

    private readonly List<Entry> _places;
    private readonly Action _onBack;
    private readonly Action<Street.Spot> _onGo;
    private readonly int _x, _y;
    private int _index;

    public MapScreen(ISpeech speech, Character character, Action<Street.Spot> onGo, Action onBack)
    {
        _speech = speech;
        _onBack = onBack;
        _onGo = onGo;
        _x = character.StreetX;
        _y = character.StreetY;
        var places = Place.All.Where(p => character.Knows(p.Id)).Select(p => new Entry(Street.At(p.Id),
            p.Id == Place.Cabin && character.HasCabin ? "Your cabin" : p.Name, p.Description)).ToList();
        // The other parts of the creek bank, once she knows the creek.
        if (character.Knows(Place.Creek))
            places.AddRange(Street.Seen(character).Where(s => s.Water.Length > 0 && s.Water != "Shallows")
                .Select(s => new Entry(s, char.ToUpperInvariant(s.Name[0]) + s.Name[1..], Rules.SpotsFor(character).First(w => w.Name == s.Water).Description)));
        _places = places.OrderBy(Steps).ToList();
    }

    private int Steps(Entry p) => Street.StepsTo(_x, _y, p.Spot);

    /// <summary>Set to show each place's position along the street.</summary>
    public Func<bool>? Coordinates { get; init; }

    private string Distance(Entry p) => (Steps(p) == 0 ? "right here" : $"{Say.Count(Steps(p), "step")} away")
        + (Coordinates?.Invoke() == true ? $", at {Street.Coordinate(p.Spot.X, p.Spot.Y)}" : "");

    private static string Called(Entry p) => p.Name;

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
                _onGo(_places[_index].Spot);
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

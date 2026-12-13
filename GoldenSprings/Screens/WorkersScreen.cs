using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>The W key: her workers. L or Enter on a name tells how that person feels about working for her.</summary>
public sealed class WorkersScreen : IScreen, IReadableScreen, ILetterList
{
    private readonly ISpeech _speech;
    private readonly Character _c;
    private readonly Action _onBack;
    private int _index;

    public WorkersScreen(ISpeech speech, Character character, Action onBack)
    {
        _speech = speech;
        _c = character;
        _onBack = onBack;
    }

    public string? ReadableText => string.Join("\n", Workers.All.Select(w => Workers.Describe(_c, w)));

    /// <summary>L is taken here, so it speaks of the worker and not of her own levels.</summary>
    public bool HasItemFor(Keys key) => key == Keys.L || ListNavigator.StartsAny(key, Workers.All.Select(w => w.Name));

    public void Enter() => _speech.Browse($"Your workers. L on a name tells their loyalty. Escape goes back. {Line()}");

    private string Line() => $"{Workers.All[_index].Name}, {_index + 1} of {Workers.All.Length}";

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.L) { _speech.Speak(Workers.LoyaltyWords(_c, Workers.All[_index])); return true; }
        if (key == Keys.Enter) { _speech.Speak($"{Workers.Describe(_c, Workers.All[_index])} {Workers.HowToHire(_c, Workers.All[_index])}"); return true; }
        if (key == Keys.Escape) { _onBack(); return true; }
        var moved = ListNavigator.Move(key, modifiers, Workers.All.Select(w => w.Name).ToList(), _index);
        if (moved == null) return false;
        _index = moved.Value;
        _speech.Browse(Line());
        return true;
    }
}

namespace GoldenSprings.Audio;

/// <summary>Every sound the player should learn, with a plain-language description.</summary>
public static class SoundCatalog
{
    public sealed record Entry(string File, string Name, string Description);

    public static readonly IReadOnlyList<Entry> All = new List<Entry>
    {
        new("dice-roll", "Dice roll", "Dice rattling and tumbling. You hear this each time you roll your character's stats."),
        new("scale-settle", "Even split", "A soft stack settling into place. You hear this when you choose an even split of your stats."),
        new("creek", "Creek", "Water bubbling over stones. This is the sound of Golden Springs creek, where you pan for gold."),
        new("footsteps", "Footsteps", "Boots walking on dirt and gravel. You hear this when you travel."),
    };
}

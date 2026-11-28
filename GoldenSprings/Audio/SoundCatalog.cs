namespace GoldenSprings.Audio;

/// <summary>Every sound the player should learn, with a plain-language description.</summary>
public static class SoundCatalog
{
    public sealed record Entry(string File, string Name, string Description, bool Music = false, bool Ambient = false);

    public static readonly IReadOnlyList<Entry> All = new List<Entry>
    {
        new("opening-music", "Opening music", "Gentle folk music with guitar, fiddle and banjo. It plays softly under the story when your adventure begins.", Music: true),
        new("dice-roll", "Dice roll", "Dice rattling and tumbling. You hear this each time you roll your character's stats."),
        new("scale-settle", "Even split", "A soft stack settling into place. You hear this when you choose an even split of your stats."),
        new("creek", "Creek", "Water bubbling over stones. It loops softly in the background whenever you are near Golden Springs creek, in town or panning.", Ambient: true),
        new("footsteps", "Footsteps", "Boots walking on dirt and gravel. You hear this when you travel."),
    };
}

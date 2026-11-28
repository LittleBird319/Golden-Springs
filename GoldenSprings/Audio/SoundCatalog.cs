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
        new("goal-chime", "Goal chime", "A bright rising chime, like a little bell. You hear this when you finish a goal."),
        new("test-scoop-0", "Test scoop, very poor", "Water swishing in the pan and nothing more. The T key plays this when a spot looks very poor."),
        new("test-scoop-2", "Test scoop, fair", "The swish, then two small glints like tiny bells. The more glints, the richer the spot."),
        new("test-scoop-4", "Test scoop, rich", "The swish, then four glints in a row. This means a rich spot."),
        new("footsteps", "Footsteps", "Boots walking on dirt and gravel. You hear this when you travel."),
    };
}

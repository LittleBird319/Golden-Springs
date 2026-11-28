namespace GoldenSprings.Characters;

public enum Gender { Female, Male }

public sealed class Stats
{
    public const int Count = 4;
    public static readonly string[] Names = { "Strength", "Endurance", "Wits", "Charm" };

    public int[] Values { get; set; } = new int[Count];

    public Stats Clone()
    {
        var copy = new Stats();
        Array.Copy(Values, copy.Values, Count);
        return copy;
    }

    public int Total => Values.Sum();
}

public sealed class Character
{
    public string Name { get; set; } = "Becky Rush";
    public Gender Gender { get; set; } = Gender.Female;
    public int Age { get; set; } = 18;
    public Stats Stats { get; set; } = new();

    /// <summary>The reason the player chose for leaving home (an id from OpeningContent).</summary>
    public string LeftHomeBecause { get; set; } = "";

    /// <summary>Money in cents, so there are never rounding surprises.</summary>
    public int MoneyCents { get; set; }

    /// <summary>True when the character arrived in Golden Springs with a child.</summary>
    public bool HasChild { get; set; }

    public List<string> Skills { get; set; } = new();

    public List<string> Items { get; set; } = new();

    /// <summary>False until the opening sequence has been played, so a save made earlier resumes it.</summary>
    public bool OpeningDone { get; set; }
}

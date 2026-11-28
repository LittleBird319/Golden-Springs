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
}

namespace GoldenSprings.Characters;

/// <summary>Builds starting stats from a point pool or from rolls (max five, player picks any).</summary>
public static class StatRoller
{
    public const int MaxRolls = 5;
    public const int MinPool = 20;
    public const int MaxPool = 40;

    /// <summary>Spreads a pool evenly across the four stats; any remainder goes to the first stats.</summary>
    public static Stats EvenSplit(int pool)
    {
        var stats = new Stats();
        for (int i = 0; i < Stats.Count; i++)
            stats.Values[i] = pool / Stats.Count + (i < pool % Stats.Count ? 1 : 0);
        return stats;
    }

    /// <summary>One roll: a random pool between the minimum and maximum, randomly divided.</summary>
    public static Stats Roll(Random rng)
    {
        int pool = rng.Next(MinPool, MaxPool + 1);
        var stats = new Stats();
        // Everyone gets at least 1 point in every stat, the rest is handed out one point at a time.
        for (int i = 0; i < Stats.Count; i++) stats.Values[i] = 1;
        for (int p = pool - Stats.Count; p > 0; p--) stats.Values[rng.Next(Stats.Count)]++;
        return stats;
    }
}

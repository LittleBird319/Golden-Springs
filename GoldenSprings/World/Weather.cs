using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// The weather of each day. It is worked out from the day and her name, not rolled, so it holds all day and loading a
/// save never changes it.
/// </summary>
public static class Weather
{
    public enum Kind { Clear, Cloudy, Windy, Cold, Rain, Storm }

    public static Kind On(Character c, int day)
    {
        if (day <= 1) return Kind.Clear;
        uint h = 2166136261;
        foreach (char ch in $"{c.Name}|weather|{day}")
        {
            h ^= ch;
            h *= 16777619;
        }
        int roll = (int)(h % 100);
        return roll < 40 ? Kind.Clear : roll < 60 ? Kind.Cloudy : roll < 70 ? Kind.Windy
            : roll < 80 ? Kind.Cold : roll < 95 ? Kind.Rain : Kind.Storm;
    }

    public static Kind Today(Character c) => On(c, c.Day);

    public static bool Wet(Kind k) => k is Kind.Rain or Kind.Storm;

    /// <summary>A night when she needs a roof and a fire.</summary>
    public static bool ColdNight(Character c) => Today(c) is Kind.Cold or Kind.Rain or Kind.Storm;

    public static string Describe(Character c) => Today(c) switch
    {
        Kind.Cloudy => "Clouds cover the sky.",
        Kind.Windy => "A hard wind is blowing.",
        Kind.Cold => "The air is sharp and cold. It will be a cold night.",
        Kind.Rain => "It is raining, and it will be a cold, wet night.",
        Kind.Storm => "A thunderstorm is rolling over the hills. It will be a cold, wet night.",
        _ => "The sky is clear.",
    };

    /// <summary>The looping sound that goes with today's weather out of doors, or null.</summary>
    public static string? Sound(Character c) => Today(c) switch
    {
        Kind.Windy => "rockface",
        Kind.Rain => "rain",
        Kind.Storm => "storm",
        _ => null,
    };
}

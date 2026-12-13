using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// The season and the weather of each day. Weather is worked out from the date and her name, not rolled, so it holds all
/// day, loading a save never changes it, and tomorrow's warning is always right.
/// </summary>
public static class Weather
{
    public enum Kind { Clear, Cloudy, Windy, Cold, Rain, Storm, Hot, Snow, Melt }

    public enum Season { Spring, Summer, Fall, Winter }

    /// <summary>How hard the weather is on her. Set from Settings.</summary>
    public enum Level { TrueToLife, Gentle, Off }

    public static Level Setting { get; set; } = Level.TrueToLife;

    /// <summary>True when weather costs her something.</summary>
    public static bool Harsh => Setting == Level.TrueToLife;

    /// <summary>The most bad days that can come in a row.</summary>
    public const int LongestSpell = 3;

    public static Season SeasonOf(int day) => Rules.StartDate.AddDays(day - 1).Month switch
    {
        3 or 4 or 5 => Season.Spring,
        6 or 7 or 8 => Season.Summer,
        9 or 10 or 11 => Season.Fall,
        _ => Season.Winter,
    };

    public static Season SeasonNow(Character c) => SeasonOf(c.Day);

    // Percent chances, in the order of Kind.
    private static int[] Odds(int day) => SeasonOf(day) switch
    {
        //                         clear cloud wind cold rain storm hot snow melt
        Season.Spring => new[] { 42, 18, 10, 5, 14, 3, 0, 0, 8 },
        Season.Summer => new[] { 50, 10, 10, 0, 1, 4, 25, 0, 0 },
        Season.Fall when Rules.StartDate.AddDays(day - 1).Month < 11 => new[] { 45, 20, 12, 10, 10, 3, 0, 0, 0 },
        Season.Fall => new[] { 25, 20, 10, 15, 25, 5, 0, 0, 0 },
        _ => new[] { 22, 18, 7, 14, 28, 4, 0, 7, 0 },
    };

    private static Kind Raw(string name, int day)
    {
        if (day <= 1) return Kind.Clear;
        uint h = 2166136261;
        foreach (char ch in $"{name}|weather|{day}")
        {
            h ^= ch;
            h *= 16777619;
        }
        int roll = (int)(h % 100);
        var odds = Odds(day);
        for (int i = 0; i < odds.Length; i++)
        {
            roll -= odds[i];
            if (roll < 0) return (Kind)i;
        }
        return Kind.Clear;
    }

    public static bool Bad(Kind k) => k is Kind.Cold or Kind.Rain or Kind.Storm or Kind.Hot or Kind.Snow or Kind.Melt;

    public static Kind On(Character c, int day)
    {
        if (Setting == Level.Off) return Kind.Clear;
        var kind = Raw(c.Name, day);
        // A break in the weather after a long bad spell.
        if (Bad(kind) && Enumerable.Range(day - LongestSpell, LongestSpell).All(d => Bad(Raw(c.Name, d)))) return Kind.Clear;
        return kind;
    }

    public static Kind Today(Character c) => On(c, c.Day);

    /// <summary>Water from the sky or off the mountains, which washes gold down for the next day.</summary>
    public static bool Wet(Kind k) => k is Kind.Rain or Kind.Storm or Kind.Melt;

    /// <summary>A night when she needs a roof and a fire.</summary>
    public static bool ColdNight(Character c) => Today(c) is Kind.Cold or Kind.Rain or Kind.Storm or Kind.Snow;

    /// <summary>Extra tiredness for each pan or swing.</summary>
    public static int ExtraFatigue(Character c) => !Harsh ? 0 : Today(c) switch
    {
        Kind.Rain or Kind.Storm => 2,
        Kind.Snow => 3,
        _ => 0,
    };

    /// <summary>Extra thirst at each part of the day.</summary>
    public static int ExtraThirst(Character c) => Harsh && Today(c) == Kind.Hot ? 12 : 0;

    /// <summary>Winter rains and snow make freight dear.</summary>
    public static int Price(Character c, int cents) =>
        Harsh && SeasonNow(c) == Season.Winter && c.Day > 1 && On(c, c.Day - 1) is Kind.Rain or Kind.Storm or Kind.Snow
            ? (cents * 6 + 4) / 5 : cents;

    public static string Describe(Character c) => Today(c) switch
    {
        Kind.Cloudy => "Clouds cover the sky.",
        Kind.Windy => "A hard wind is blowing.",
        Kind.Cold => "The air is sharp and cold. It will be a cold night.",
        Kind.Rain => "It is raining, and it will be a cold, wet night.",
        Kind.Storm => "A thunderstorm is rolling over the hills. It will be a cold, wet night.",
        Kind.Hot => "The day is fiercely hot. Drink often. The creek is low, and the gravel bar shows more of itself.",
        Kind.Snow => "Snow is falling. It will be a cold night.",
        Kind.Melt => "Snowmelt has the creek running high and fast." + (Harsh ? " The gravel bar is under water today." : ""),
        _ => "The sky is clear.",
    };

    /// <summary>A word of warning about tomorrow, so nothing takes her by surprise.</summary>
    public static string Warning(Character c) => Setting == Level.Off ? "" : On(c, c.Day + 1) switch
    {
        Kind.Rain => "The clouds say rain is coming tomorrow.",
        Kind.Storm => "Old hands say a storm is due tomorrow.",
        Kind.Cold => "It looks to turn cold tomorrow.",
        Kind.Hot => "Tomorrow promises to be very hot.",
        Kind.Snow => "The sky looks heavy. Snow is coming tomorrow.",
        Kind.Melt => "The snow is melting up high. The creek will rise tomorrow.",
        _ => "",
    };

    /// <summary>Said on the first morning of a new season.</summary>
    public static string SeasonNews(Character c)
    {
        if (Setting == Level.Off || c.Day <= 1 || SeasonOf(c.Day) == SeasonOf(c.Day - 1)) return "";
        return SeasonNow(c) switch
        {
            Season.Spring => "Spring has come. Snowmelt will raise the creek now and then.",
            Season.Summer => "Summer has come. Expect hot days and a low creek.",
            Season.Fall => "Fall has come. The big rains are on the way, so stack your firewood.",
            _ => "Winter has come, with long rains and some snow." + (Harsh ? " After bad weather, goods cost more at Hattie's." : ""),
        };
    }

    /// <summary>The looping sound that goes with today's weather out of doors, or null.</summary>
    public static string? Sound(Character c) => Today(c) switch
    {
        Kind.Windy or Kind.Snow => "rockface",
        Kind.Rain or Kind.Storm => "rain",
        Kind.Hot => "crickets",
        _ => null,
    };
}

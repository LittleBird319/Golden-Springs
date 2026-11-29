using GoldenSprings.Characters;
using GoldenSprings.Opening;

namespace GoldenSprings.World;

/// <summary>The numbers that make the early game tick. Prices and their sources are written up in docs/PRICES-1848.md.</summary>
public static class Rules
{
    public const int MealCents = 12;
    public const int MealRelief = 50;
    public const int HungerPerSession = 15;
    public const int ThirstPerSession = 20;
    public const int HungerPerNight = 20;
    public static readonly string[] DayParts = { "morning", "midday", "afternoon" };

    public sealed record Spot(string Name, string Description, int MinGrains, int MaxGrains, int ChanceBonusPercent);

    public static readonly Spot[] Spots =
    {
        new("Shallows", "Easy, sandy water near the bank. Small flecks, but they turn up often.", 2, 6, 10),
        new("Bend", "Where the creek slows and drops its heavier flecks.", 3, 11, 0),
        new("Rocky gravel bar", "Cold, deep, heavy work, but the richest pans.", 6, 20, -10),
    };

    /// <summary>The spots she can pan. Her own claim joins the list once she has staked one.</summary>
    public static Spot[] SpotsFor(Character c) => Gear.Has(c, Gear.Claim)
        ? Spots.Append(new Spot("Your claim", "Your own staked ground, recorded in Ezra Penny's book. Nobody else pans here.", 5, 16, 5)).ToArray()
        : Spots;

    public const int SandPoints = 1;
    public const int FlakePoints = 2;
    public const int NuggetPoints = 5;
    public const int NuggetGrains = 12;
    public const int NuggetsPerBoost = 10;
    public const int MaxBoostSteps = 5;

    /// <summary>Practice boost: every ten nuggets adds 5 percent, up to 25 percent. It helps points, find chance and grains.</summary>
    public static int BoostSteps(Character c) => Math.Min(MaxBoostSteps, c.PanningNuggets / NuggetsPerBoost);
    public static int BoostPercent(Character c) => 5 * BoostSteps(c);
    public static bool AutoPanUnlocked(Character c) => BoostSteps(c) >= MaxBoostSteps;

    /// <summary>Points for a pan, with the boost. A fraction of a point is won by chance, so the boost always averages out.</summary>
    public static int Award(Character c, int basePoints, Random rng)
    {
        double exact = basePoints * (100 + BoostPercent(c)) / 100.0;
        int whole = (int)exact;
        return whole + (rng.NextDouble() < exact - whole ? 1 : 0);
    }

    /// <summary>What the boost says after a nugget, or an empty string if the count did not reach a new step.</summary>
    public static string BoostNews(Character c)
    {
        if (c.PanningNuggets == 0 || c.PanningNuggets % NuggetsPerBoost != 0 || c.PanningNuggets / NuggetsPerBoost > MaxBoostSteps) return "";
        int steps = c.PanningNuggets / NuggetsPerBoost;
        return steps >= MaxBoostSteps
            ? $" That is {c.PanningNuggets} nuggets. Your panning boost has reached its limit of {5 * steps} percent, and you have unlocked a new automatic feature: auto pan. While panning, press A and you will pan all your remaining pans at once."
            : $" That is {c.PanningNuggets} nuggets. Your panning boost is now {5 * steps} percent.";
    }

    /// <summary>Points needed to reach a level: 100 for level 2, then 200, 300, 400 more, and so on.</summary>
    public static int PointsForLevel(int level) => 50 * (level - 1) * level;

    public static int PanningLevel(Character c)
    {
        int level = 1;
        while (c.PanningPoints >= PointsForLevel(level + 1)) level++;
        return level;
    }

    /// <summary>The L key: level, points, and how far to the next level.</summary>
    public static string LevelText(Character c)
    {
        int level = PanningLevel(c);
        int next = PointsForLevel(level + 1);
        return $"Panning, level {level}. You have {c.PanningPoints} points, and need {next - c.PanningPoints} more to reach level {level + 1}. " +
               "A sand pan earns 1 point, a flake 2, and a nugget 5. " + BoostLine(c);
    }

    private static string BoostLine(Character c)
    {
        if (AutoPanUnlocked(c)) return $"You have found {c.PanningNuggets} nuggets. Your panning boost is at its limit, {BoostPercent(c)} percent, and auto pan is unlocked.";
        int toNext = NuggetsPerBoost - c.PanningNuggets % NuggetsPerBoost;
        return BoostSteps(c) == 0
            ? $"You have found {c.PanningNuggets} nuggets. Find {toNext} more to start your panning boost."
            : $"You have found {c.PanningNuggets} nuggets. Your panning boost is {BoostPercent(c)} percent. {toNext} more nuggets raise it.";
    }

    /// <summary>Stats after hunger and thirst have taken their toll: hunger saps Strength and Endurance, thirst saps Endurance and Wits.</summary>
    public static (int Strength, int Endurance, int Wits, int Charm) Effective(Character c)
    {
        int h = Penalty(c.Hunger), t = Penalty(c.Thirst);
        var v = c.Stats.Values;
        return (Math.Max(1, v[0] - h), Math.Max(1, v[1] - h - t), Math.Max(1, v[2] - t), v[3]);
    }

    private static int Penalty(int need) => need >= 80 ? 2 : need >= 50 ? 1 : 0;

    public static string HungerWord(int hunger) =>
        hunger < 25 ? "not hungry" : hunger < 50 ? "a little hungry" : hunger < 80 ? "hungry" : "starving";

    public static string ThirstWord(int thirst) =>
        thirst < 25 ? "not thirsty" : thirst < 50 ? "a little thirsty" : thirst < 80 ? "thirsty" : "parched";

    public static int PansPerSession(Character c) => 3 + Effective(c).Endurance / 4 + (Gear.Has(c, Gear.Boots) ? 1 : 0);

    /// <summary>Chance, in percent, that a pan holds gold. Wits help her read the sand; practice helps too.</summary>
    public static int FindChance(Character c, Spot spot) =>
        Math.Clamp((20 + 2 * Effective(c).Wits + 3 * PanningLevel(c) + spot.ChanceBonusPercent + (Gear.Has(c, Gear.TinPan) ? 5 : 0)) * (100 + BoostPercent(c)) / 100, 5, 90);

    /// <summary>Grains found in a pan that has gold; Strength lets her work more gravel.</summary>
    public static int Grains(Character c, Spot spot, Random rng) =>
        (rng.Next(spot.MinGrains, spot.MaxGrains + 1) + Effective(c).Strength / 2 + (Gear.Has(c, Gear.Shovel) ? 2 : 0)) * (100 + BoostPercent(c)) / 100;

    /// <summary>What the store pays for her gold. Charm talks the price up by that many percent.</summary>
    public static int SellValueCents(Character c) =>
        (int)(c.GoldGrains * 10L / 3 * (100 + Effective(c).Charm) / 100);

    /// <summary>The poke holds gold dust only. Money lives in her pocket.</summary>
    public static string PokeText(Character c) => c.GoldGrains == 0
        ? $"Your poke is empty. It can carry {c.PokeCapacityGrains} grains of gold."
        : $"Your poke holds {SpokenGold(c.GoldGrains)} of the {c.PokeCapacityGrains} grains it can carry.";

    public static int PokeRoom(Character c) => Math.Max(0, c.PokeCapacityGrains - c.GoldGrains);

    public static string SpokenGold(int grains) => $"{grains} {(grains == 1 ? "grain" : "grains")} of gold";

    /// <summary>The day she arrived in Golden Springs.</summary>
    public static readonly DateTime StartDate = new(1848, 4, 3);

    /// <summary>The D key: the calendar date and time of day.</summary>
    public static string DateAndTime(Character c) =>
        $"{StartDate.AddDays(c.Day - 1).ToString("dddd, MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture)}, {DayParts[c.DayPart]}. Day {c.Day} in Golden Springs.";

    /// <summary>The C key: what she is carrying.</summary>
    public static string Cash(Character c) =>
        $"You have {OpeningContent.SpokenMoney(c.MoneyCents)} in your pocket. {PokeText(c)}";

    /// <summary>The T key: a free test scoop that says roughly how rich a spot is. Sharp Wits make it reliable.</summary>
    public static (string Text, int Level) TestPan(Character c, Spot spot, Random rng)
    {
        double average = ((spot.MinGrains + spot.MaxGrains) / 2.0 + Effective(c).Strength / 2 + (Gear.Has(c, Gear.Shovel) ? 2 : 0)) * (100 + BoostPercent(c)) / 100.0;
        double perPan = FindChance(c, spot) / 100.0 * average;
        int level = perPan < 2.2 ? 0 : perPan < 2.8 ? 1 : perPan < 3.2 ? 2 : perPan < 3.7 ? 3 : 4;
        if (Effective(c).Wits <= 4 && rng.Next(100) < 30)
            level = Math.Clamp(level + (rng.Next(2) == 0 ? -1 : 1), 0, 4);
        var words = new[] { "very poor", "poor", "fair", "good", "rich" };
        return ($"You swirl a small test scoop from the {spot.Name.ToLowerInvariant()}. The sand looks {words[level]}.", level);
    }

    public static string Clock(Character c) => $"Day {c.Day}, {DayParts[c.DayPart]}";

    /// <summary>One session is done: time moves on, and she gets hungrier and thirstier. Returns what to say.</summary>
    public static string EndSession(Character c, bool foundGold)
    {
        c.Hunger = Math.Min(100, c.Hunger + HungerPerSession);
        c.Thirst = Math.Min(100, c.Thirst + ThirstPerSession);
        var notes = new List<string>();
        c.DayPart++;
        if (c.DayPart >= DayParts.Length)
        {
            c.DayPart = 0;
            c.Day++;
            c.Hunger = Math.Min(100, c.Hunger + HungerPerNight);
            notes.Add($"Night falls, and you rest. It is morning on day {c.Day}.");
        }
        if (c.Hunger >= 40) notes.Add($"You are {HungerWord(c.Hunger)}.");
        if (c.Thirst >= 40) notes.Add($"You are {ThirstWord(c.Thirst)}.");
        return string.Join(" ", notes);
    }

    /// <summary>The H key: how she feels right now, and what hunger and thirst are costing her.</summary>
    public static string Condition(Character c)
    {
        var parts = new List<string> { $"You are {HungerWord(c.Hunger)} and {ThirstWord(c.Thirst)}." };
        int h = Penalty(c.Hunger), t = Penalty(c.Thirst);
        if (h > 0) parts.Add($"Hunger is lowering your Strength and Endurance by {h}.");
        if (t > 0) parts.Add($"Thirst is lowering your Endurance and Wits by {t}.");
        if (h == 0 && t == 0) parts.Add("You feel fine.");
        else if (c.Hunger >= 50 && c.Thirst < 50) parts.Add(c.Knows(Place.BoardingHouse) ? "A meal would help." : "Maybe Dusty knows where to get a meal.");
        else if (c.Thirst >= 50 && c.Hunger < 50) parts.Add("A drink from the creek would help.");
        else if (c.Hunger >= 50 && c.Thirst >= 50) parts.Add(c.Knows(Place.BoardingHouse) ? "You need a meal and a drink." : "You need a drink from the creek, and maybe Dusty knows where to get a meal.");
        return string.Join(" ", parts);
    }

    public static string Status(Character c)
    {
        var e = Effective(c);
        var s = c.Stats.Values;
        string Stat(string n, int baseV, int eff) => eff == baseV ? $"{n} {baseV}" : $"{n} {baseV}, now {eff}";
        return $"{c.Name}, age {c.Age}. {Clock(c)}. " +
               $"{Stat("Strength", s[0], e.Strength)}. {Stat("Endurance", s[1], e.Endurance)}. " +
               $"{Stat("Wits", s[2], e.Wits)}. {Stat("Charm", s[3], e.Charm)}. " +
               $"You are {HungerWord(c.Hunger)} and {ThirstWord(c.Thirst)}. " +
               $"You have {OpeningContent.SpokenMoney(c.MoneyCents)} in your pocket. {PokeText(c)} " +
               $"Panning level {PanningLevel(c)}. {Goals.Current(c)}";
    }
}

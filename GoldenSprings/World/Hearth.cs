using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>Her cabin's chimney and fire. Sizes and history are explained in docs/CHIMNEYS-1848.md.</summary>
public static class Hearth
{
    public const string Stick = "stick", Stone = "stone";
    public const int StickLogs = 8, StoneLogs = 2, StoneLoads = 6;
    private const int TooTired = 90;
    private const int SecondsPerHour = Rules.SecondsPerDay / 16;

    public static bool Burning(Character c) => c.HasCabin && c.FireDay == c.Day;

    /// <summary>One hauled load of fieldstone from the rock face to her cabin.</summary>
    public static string HaulStone(Character c)
    {
        if (c.Fatigue >= TooTired) return "You are too worn out to haul stone. Rest first.";
        // A fed mule takes a second load on the same trip.
        int loads = Mule.Working(c) ? Math.Max(1, Math.Min(2, StoneLoads - c.StoneStacked)) : 1;
        c.StoneStacked += loads;
        c.Fatigue = Math.Min(100, c.Fatigue + 10);
        Rules.AddEffort(c, 0, 2);
        var passed = Pass(c, SecondsPerHour / 2);
        var how = loads > 1 ? $"You and {Mule.Name(c)} haul two loads of fieldstone to your cabin." : "You gather fieldstone and haul a load to your cabin.";
        return $"{how} {c.StoneStacked} of {StoneLoads} loads {(c.StoneStacked == 1 ? "is" : "are")} there. {passed}".TrimEnd();
    }

    public static bool NeedsStone(Character c) => c.HasCabin && c.Chimney != Stone && c.StoneStacked < StoneLoads;

    public static string Build(Character c, string kind)
    {
        int logs = kind == Stone ? StoneLogs : StickLogs;
        if (Rules.MinuteOfDay(c) >= Homestead.LatestStartMinute) return "It is too late in the day to start a chimney. Start before 1 in the afternoon.";
        if (c.CabinLogs < logs) return $"That takes {Say.Count(logs, "log")} from your stack, and you have {c.CabinLogs} stacked.";
        if (kind == Stone && c.StoneStacked < StoneLoads)
            return $"A stone chimney takes {StoneLoads} loads of stone from the rock face, and you have {c.StoneStacked}.";
        if (c.Fatigue >= TooTired) return "You are too worn out to build a chimney. Rest first.";
        c.CabinLogs -= logs;
        if (kind == Stone) c.StoneStacked -= StoneLoads;
        c.Chimney = kind;
        c.Fatigue = Math.Min(100, c.Fatigue + (kind == Stone ? 40 : 25));
        Rules.AddEffort(c, 0, 5);
        Rules.AddEffort(c, 2, 3);
        var passed = Pass(c, SecondsPerHour * (kind == Stone ? 6 : 3));
        var how = kind == Stone
            ? "You lay the fieldstone in wet clay, course on course, and set a flat hearthstone. Your stone chimney stands, and it will not burn."
            : "You stack split sticks into a chimney and daub them thick with clay, inside and out. It will draw well, though a stick chimney can catch fire.";
        return $"{how} {passed}".TrimEnd();
    }

    /// <summary>Chance, in percent, that a stick chimney catches when she lights the fire.</summary>
    public static int CatchChance(Character c) => c.Chimney != Stick ? 0 : Weather.Today(c) switch
    {
        Weather.Kind.Windy or Weather.Kind.Storm => 20,
        Weather.Kind.Rain => 3,
        _ => 8,
    };

    public static string Light(Character c, Random? rng = null)
    {
        if (c.Chimney == "") return "You need a chimney first.";
        if (c.CabinLogs < 1) return "You need a log from your stack to burn.";
        c.CabinLogs--;
        c.FireDay = c.Day;
        if ((rng ?? Random.Shared).Next(100) < CatchChance(c))
        {
            c.ChimneyAblaze = true;
            return "You light the fire. Then you hear a roar overhead. Your stick chimney has caught fire!";
        }
        return "You split a log and light it. The fire catches, and your cabin grows warm.";
    }

    public static string PutOut(Character c)
    {
        c.FireDay = 0;
        return "You scatter the coals and smother them with ash until the last one is dark.";
    }

    public static string DouseWithBucket(Character c)
    {
        c.WaterByHearth = false;
        c.ChimneyAblaze = false;
        c.FireDay = 0;
        return "You heave your bucket of water up the chimney. It hisses, and the flames die. Your chimney is saved.";
    }

    public static string DouseFromCreek(Character c, Random? rng = null)
    {
        c.Fatigue = Math.Min(100, c.Fatigue + 20);
        if ((rng ?? Random.Shared).Next(100) >= 60) return "You come back too late. " + PushAway(c);
        c.ChimneyAblaze = false;
        c.FireDay = 0;
        return "You run to the creek and back, and throw the water on the flames. The fire is out, and your chimney is saved.";
    }

    /// <summary>Stick chimneys were built so they could be pushed over to save the house.</summary>
    public static string PushAway(Character c)
    {
        c.ChimneyAblaze = false;
        c.FireDay = 0;
        c.Chimney = "";
        return "You push the burning chimney away from the wall, and it falls in the dirt. Your cabin is safe, but you will need a new chimney.";
    }

    private static string Pass(Character c, int seconds)
    {
        var notes = new List<string>();
        for (int i = 0; i < seconds; i++)
            if (Rules.PassASecond(c) is { Length: > 0 } note) notes.Add(note);
        return string.Join(" ", notes);
    }
}

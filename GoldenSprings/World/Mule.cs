using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>A mule bought from Tom Ashby. She needs a stable and oats, carries logs and stone, and wears the saddlebags.</summary>
public static class Mule
{
    public const int StableLogs = 10, PriceCents = 1200, CarryLb = 150, OatsFeeds = 7, SaddlebagGrains = 1000;
    private const int TooTired = 90;

    public static string Name(Character c) => c.MuleName.Length > 0 ? c.MuleName : "your mule";

    /// <summary>A mule fed today or yesterday will work.</summary>
    public static bool Working(Character c) => c.HasMule && c.MuleFedDay >= c.Day - 1;

    public static bool Hungry(Character c) => c.HasMule && c.MuleFedDay < c.Day;

    public static string BuildStable(Character c)
    {
        if (c.HasStable) return "Your stable is already built.";
        if (!c.HasCabin) return "Raise your cabin first, so there is a home for the stable to stand beside.";
        if (c.CabinLogs < StableLogs) return $"A stable takes {Say.Count(StableLogs, "log")} from your stack, and you have {c.CabinLogs} stacked.";
        if (!Gear.Has(c, Gear.StableNails) && Storage.Owns(c, Gear.StableNails)) return "Your sack of stable nails is where you put it. Bring it here.";
        if (!Gear.Has(c, Gear.StableNails)) return "You need a sack of stable nails. Hattie Mercer's general store sells them.";
        if (c.Fatigue >= TooTired) return "You are too worn out to build. Rest first.";
        c.CabinLogs -= StableLogs;
        c.Items.Remove(Gear.StableNails);
        c.HasStable = true;
        c.Fatigue = Math.Min(100, c.Fatigue + 20);
        Rules.AddEffort(c, 0, 6);
        var passed = Chores.Pass(c, 240);
        return $"You set the posts, nail up the walls and hang a half door. You have a stable, with room for one mule. {passed}".TrimEnd();
    }

    public static string Buy(Character c)
    {
        if (c.HasMule) return "You already have a mule.";
        if (!c.HasStable) return "Tom shakes his head. Build her a stable first.";
        int cost = News.Cost(c, PriceCents);
        if (c.MoneyCents < cost) return $"Tom wants {Chores.Money(cost)} for the mule, and you don't have it yet.";
        c.MoneyCents -= cost;
        c.HasMule = true;
        c.MuleFedDay = c.Day;
        return "Tom counts your money twice and hands you the lead rope. The mule looks you over, sighs, and follows you.";
    }

    public static string Feed(Character c)
    {
        if (!c.HasMule) return "You have no mule to feed.";
        if (!Hungry(c)) return $"{Capital(Name(c))} has had her oats today.";
        if (c.MuleOats < 1) return "You are out of oats. Hattie Mercer's general store sells them by the sack.";
        c.MuleOats--;
        c.MuleFedDay = c.Day;
        var left = c.MuleOats == 0 ? "That was the last of the oats." : $"You have oats for {Say.Count(c.MuleOats, "more day")}.";
        return $"You pour oats in the trough and {Name(c)} munches them down. {left}";
    }

    public static string Pet(Character c) => $"You scratch {Name(c)} behind her long ears. She leans into you until you nearly fall over.";

    public static string Morning(Character c)
    {
        if (!c.HasMule || Working(c)) return "";
        return $"{Capital(Name(c))} is hungry and won't carry anything until she is fed.";
    }

    public static string Status(Character c) =>
        $"{Capital(Name(c))} {(Working(c) ? $"carries up to {CarryLb} pounds for you" : "is hungry and will not carry")}. Oats for {Say.Count(c.MuleOats, "day")}.";

    public static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}

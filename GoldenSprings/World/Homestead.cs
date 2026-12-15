using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>Coffee, the cabin and the bed. Prices and sizes are explained in docs/PRICES-1848.md.</summary>
public static class Homestead
{
    // ---- Coffee: the boarding house pours it for a nickel, the Golden Goose brews it better for a dime.

    public const int CoffeeCents = 5, CoffeeThirst = 40, CoffeeFatigue = 20;
    public const int GooseCoffeeCents = 10, GooseCoffeeThirst = 60, GooseCoffeeFatigue = 40;

    /// <summary>Drinks a cup if she can pay. Returns what happened, or null if she can't afford it.</summary>
    public static string? Coffee(Character c, bool goose)
    {
        int cents = News.Cost(c, goose ? GooseCoffeeCents : CoffeeCents);
        if (c.MoneyCents < cents) return null;
        c.MoneyCents -= cents;
        c.Thirst = Math.Max(0, c.Thirst - (goose ? GooseCoffeeThirst : CoffeeThirst));
        c.Fatigue = Math.Max(0, c.Fatigue - (goose ? GooseCoffeeFatigue : CoffeeFatigue));
        var cup = goose ? "Hen pours you a cup of her good coffee, fresh ground, with a spoon of sugar." : "Widow Bell pours you a tin cup of strong, plain coffee.";
        return cup;
    }

    public const int BeanCups = 10;

    /// <summary>Coffee the 1848 way: green beans roasted in a skillet, crushed, and boiled in a pot over her own fire.</summary>
    /// <summary>The pot can be in her pack, in one of her chests, or set down at the cabin.</summary>
    public static bool PotAtHome(Character c) =>
        Gear.Has(c, Gear.CoffeePot) || c.Chests.Any(x => x.Items.Contains(Gear.CoffeePot)) ||
        (c.LeftAt.TryGetValue(Place.Cabin, out var pile) && pile.Items.Contains(Gear.CoffeePot));

    public static string HomeCoffee(Character c)
    {
        if (!PotAtHome(c)) return "You need your coffee pot. Hattie Mercer's general store sells them.";
        if (c.CoffeeCups <= 0) return "You are out of coffee beans. Hattie Mercer's general store sells them by the sack.";
        if (!Hearth.Burning(c)) return "Light a fire first, so you have something to boil it on.";
        c.CoffeeCups--;
        c.CoffeeMade = true;
        c.Thirst = Math.Max(0, c.Thirst - CoffeeThirst);
        c.Fatigue = Math.Max(0, c.Fatigue - CoffeeFatigue);
        var left = c.CoffeeCups == 0 ? "That was the last of your beans." : $"You have beans for {Say.Count(c.CoffeeCups, "more cup")}.";
        return $"You roast a handful of green beans in the skillet, crush them in a cloth with a stone, and boil them in your pot. It is strong and hot. {left}";
    }

    /// <summary>Places she has reason to know are put on her map, even if she has never walked up to them.</summary>
    public static void LearnPlaces(Character c)
    {
        void Learn(bool reason, string id) { if (reason && !c.Knows(id)) c.KnownPlaces.Add(id); }
        Learn(Gear.Has(c, Gear.Axe) || c.Skills.Contains(Rules.WoodcuttingSkill) || c.Logs > 0, Place.Woodlot);
        Learn(Rules.MiningUnlocked(c), Place.RockFace);
        Learn(Rules.PanningLevel(c) >= CabinLevel || c.HasCabin || c.CabinLogs > 0, Place.Cabin);
    }

    // ---- The cabin: one small room of notched logs.

    public const int CabinLevel = 4;
    public const int CabinLogsNeeded = 40;
    public const int LatestStartMinute = 13 * 60;
    public const int BuildSeconds = Rules.SecondsPerDay / 2; // eight game hours
    public const int BunkLogs = 3;

    /// <summary>Unloads the logs she carries onto the stack at her site.</summary>
    public static string Stack(Character c)
    {
        int n = c.Logs;
        c.CabinLogs += n;
        c.Logs = 0;
        return $"You stack {Say.Count(n, "log")} at your site. {Progress(c)}";
    }

    /// <summary>Picks up as many stacked logs as she can carry, to sell.</summary>
    public static string TakeLogs(Character c)
    {
        int n = 0;
        while (c.CabinLogs > 0 && Rules.CarriedLb(c) + Rules.LogWeightLb <= Rules.CarryLimitLb(c))
        {
            c.CabinLogs--;
            c.Logs++;
            n++;
        }
        if (n == 0) return "You can't carry another log right now";
        return $"You take {Say.Count(n, "log")} from your stack. {Say.Count(c.CabinLogs, "log")} {(c.CabinLogs == 1 ? "is" : "are")} left";
    }

    public static string Progress(Character c)
    {
        if (c.HasCabin) return $"You have {Say.Count(c.CabinLogs, "log")} stacked by your cabin.";
        int left = Math.Max(0, CabinLogsNeeded - c.CabinLogs);
        var logs = $"{c.CabinLogs} of {CabinLogsNeeded} logs {(c.CabinLogs == 1 ? "is" : "are")} stacked.";
        return left > 0 ? $"{logs} You need {Say.Count(left, "more log")}." : $"{logs} That is enough for the walls and roof.";
    }

    /// <summary>Why she can't raise the cabin yet, or "" if she can.</summary>
    public static string CabinBlocker(Character c)
    {
        if (Rules.PanningLevel(c) < CabinLevel) return $"You can raise a cabin once you reach panning level {CabinLevel}.";
        if (c.CabinLogs < CabinLogsNeeded) return Progress(c);
        if (!Gear.Has(c, Gear.CabinNails) && Storage.Owns(c, Gear.CabinNails)) return "Your sack of cabin nails is where you put it. Bring it here.";
        if (!Gear.Has(c, Gear.CabinNails)) return $"You need a sack of cabin nails. Hattie Mercer's general store sells them for {Opening.OpeningContent.SpokenMoney(News.Price(c, 300))}.";
        if (Rules.MinuteOfDay(c) >= LatestStartMinute) return "It takes eight hours to raise a cabin. Start before 1 in the afternoon.";
        return "";
    }

    /// <summary>A whole working day: the logs go up, the clock moves eight hours, and she is worn.</summary>
    public static string Raise(Character c)
    {
        c.Items.Remove(Gear.CabinNails);
        c.CabinLogs -= CabinLogsNeeded;
        var passed = new List<string>(); // noon and the five o'clock warning go by while she works
        for (int i = 0; i < BuildSeconds; i++)
            if (Rules.PassASecond(c) is { Length: > 0 } note) passed.Add(note);
        c.HasCabin = true;
        c.Fatigue = Math.Min(100, c.Fatigue + 50);
        Rules.AddEffort(c, 0, 10);
        Rules.AddEffort(c, 1, 10);
        return "Tom Ashby comes over to lend a hand. You notch the logs, roll them up one course at a time, split shakes for the roof and hang a door. " +
               $"When you finish, you have a cabin of your own. It is {Rules.SpokenTime(Rules.MinuteOfDay(c))}." +
               (passed.Count > 0 ? " While you worked: " + string.Join(" ", passed) : "");
    }

    public static string BuildBunk(Character c)
    {
        c.CabinLogs -= BunkLogs;
        c.Items.Remove(Gear.BedNails);
        c.HasBunk = true;
        c.Fatigue = Math.Min(100, c.Fatigue + 20);
        Rules.AddEffort(c, 2, 3);
        return "You set one post out from the corner, run a rail from it into each wall, lay split slats across, and pile on a sack of dry straw. You have a bed.";
    }
}

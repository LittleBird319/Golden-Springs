using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// A claim plays out as it is panned. She can stake a fresh one up the creek, then sell the old ground or have someone
/// work it on shares. A long tom makes the old ground pay better.
/// </summary>
public static class OldClaim
{
    public const int ThinAt = 300, OutAt = 500, SaleCents = 500, LongTomCents = 200, ShareGrains = 6, LongTomGrains = 10;

    public static bool Thin(Character c) => c.ClaimPans >= ThinAt;
    public static bool PlayedOut(Character c) => c.ClaimPans >= OutAt;
    /// <summary>Taken off the find chance while she pans worn ground.</summary>
    public static int Penalty(Character c) => PlayedOut(c) ? 15 : Thin(c) ? 6 : 0;

    /// <summary>Counts a pan on her claim, and says when the ground is wearing out.</summary>
    public static string Panned(Character c)
    {
        if (!Gear.Has(c, Gear.Claim)) return "";
        c.ClaimPans++;
        return c.ClaimPans == ThinAt ? " The gravel on your claim is getting thin. Ezra Penny can sell you fresh ground up the creek when you are ready."
            : c.ClaimPans == OutAt ? " Your claim is about played out. Stake new ground with Ezra Penny."
            : "";
    }

    public static string StakeNew(Character c)
    {
        if (!Thin(c)) return "Your claim still pays. Keep working it.";
        if (c.HasOldClaim) return "Sell your old claim before you stake another.";
        if (c.MoneyCents < Gear.ClaimCents) return $"A new claim costs {Chores.Money(Gear.ClaimCents)}, and you have {Chores.Money(c.MoneyCents)}.";
        c.MoneyCents -= Gear.ClaimCents;
        c.ClaimPans = 0;
        c.HasOldClaim = true;
        return "Ezra Penny writes a new line in his book. Your fresh ground is up the creek bank, past the bend, and your old claim is still yours.";
    }

    public static string Sell(Character c, int cents)
    {
        if (!c.HasOldClaim) return "You have no old claim to sell.";
        c.HasOldClaim = false;
        c.SharePartner = "";
        c.HasLongTom = false;
        c.MoneyCents += cents;
        return $"You sell your old claim to another miner for {Chores.Money(cents)}.";
    }

    public static string SetPartner(Character c, Workers.Worker w)
    {
        c.SharePartner = w.Id;
        return $"{w.Name} will work your old claim on shares. You will find your half each morning.";
    }

    public static string BuildLongTom(Character c)
    {
        if (c.HasLongTom) return "You have a long tom there already.";
        int cost = News.Cost(c, LongTomCents);
        if (c.MoneyCents < cost) return $"The lumber costs {Chores.Money(cost)}, and you don't have it.";
        c.MoneyCents -= cost;
        c.HasLongTom = true;
        var passed = Chores.Pass(c, 240);
        return "You nail Tom's boards into a long sloping trough with a screen at the foot. Your old claim has a long tom." + passed;
    }

    /// <summary>Her half of what the old claim gave yesterday. Gold that won't fit in the poke waits for her.</summary>
    public static string Morning(Character c, Random rng)
    {
        if (!c.HasOldClaim || c.SharePartner == "") return c.ShareGold > 0 ? Collect(c) : "";
        var w = Workers.All.FirstOrDefault(x => x.Id == c.SharePartner);
        if (w == null) return "";
        int grains = (c.HasLongTom ? LongTomGrains : ShareGrains) * w.Yield / 100 + rng.Next(3);
        var note = "";
        if (w.Id == "corbin" && rng.Next(3) == 0) { grains /= 2; note = " Your share looks thin."; }
        c.ShareGold += grains;
        return $"{w.Name} worked your old claim. {Collect(c)}{note}";
    }

    private static string Collect(Character c)
    {
        int take = Math.Min(c.ShareGold, Rules.PokeRoom(c));
        if (take <= 0) return "Your share is waiting, but your poke is full.";
        int before = c.GoldGrains;
        Rules.AddGreedy(c, take);
        c.ShareGold -= take;
        return $"Your half is {Rules.SpokenGold(take)}.{Rules.BagNews(c, before)}";
    }
}

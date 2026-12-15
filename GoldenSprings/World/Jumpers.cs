using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>Claim jumpers. They only trouble someone with a claim, give fair warning, and never take what is in the strongbox.</summary>
public static class Jumpers
{
    public const int FirstDay = 20, DaysApart = 8, StrongboxCents = 400, PuppyCents = 100, PenLogs = 4, DogGrownDays = 10;

    public static bool Waiting(Character c) => c.JumperDay > 0;
    private static bool Woman(Character c) => (c.JumperDay & 1) == 0;
    public static string Them(Character c) => Woman(c) ? "her" : "him";
    public static bool HasDog(Character c) => c.DogDay > 0;
    public static bool DogGrown(Character c) => HasDog(c) && c.Day - c.DogDay >= DogGrownDays;
    /// <summary>In 1848 a dog ate from the table: scraps, bones and crusts. No shop sold food for dogs.</summary>
    public static bool DogHungry(Character c) => HasDog(c) && c.DogFedDay < c.Day;

    /// <summary>A dog missed for two days has no fight in it until fed.</summary>
    public static bool DogWeak(Character c) => HasDog(c) && c.DogFedDay > 0 && c.DogFedDay < c.Day - 1;

    public static string FeedDog(Character c)
    {
        if (!DogHungry(c)) return $"{Capital(DogName(c))} has eaten today.";
        if (!c.HasScraps) return "You have no table scraps. Eat a meal first, and save some back.";
        c.HasScraps = false;
        c.DogFedDay = c.Day;
        return $"You set down the scraps you saved: crusts, a bit of fat and a good bone. {Capital(DogName(c))} finishes every bite and wags at you.";
    }

    public static string DogMorning(Character c)
    {
        if (!HasDog(c)) return "";
        if (c.DogFedDay == 0) c.DogFedDay = c.Day; // a dog from before feeding began starts out fed
        return DogWeak(c) ? $"{Capital(DogName(c))} is hungry, and has no fight left until fed your table scraps." : "";
    }

    public static string DogName(Character c) => c.DogName.Length > 0 ? c.DogName : "your dog";

    public static string DogBeside(Character c) =>
        $"{Capital(DogName(c))} {(DogGrown(c) ? "trots up beside you" : "tumbles along at your heels")}";

    /// <summary>Now and then, word comes that someone is on her ground.</summary>
    public static string Morning(Character c, Random rng)
    {
        if (!Gear.Has(c, Gear.Claim) || Waiting(c) || c.Day < FirstDay || c.Day - c.LastJumperDay < DaysApart || rng.Next(6) != 0) return "";
        c.JumperDay = c.LastJumperDay = c.Day;
        return $"Word is a claim jumper is on your ground at the creek. {(Woman(c) ? "She" : "He")} will not leave on {(Woman(c) ? "her" : "his")} own.";
    }

    public static int WinChance(Character c, bool withDog)
    {
        var e = Rules.Effective(c);
        return Math.Clamp(30 + 3 * e.Strength + e.Endurance + (withDog && DogGrown(c) && !DogWeak(c) ? 30 : 0), 20, 95);
    }

    /// <summary>A scuffle. True if she sees the jumper off.</summary>
    public static (bool Won, string Said) Fight(Character c, bool withDog, Random rng)
    {
        var who = Woman(c) ? "woman" : "man";
        bool won = rng.Next(100) < WinChance(c, withDog);
        var opening = withDog && DogGrown(c) && !DogWeak(c)
            ? $"{Capital(DogName(c))} flies at the claim jumper, barking, and you wade in behind."
            : withDog && DogGrown(c)
                ? $"{Capital(DogName(c))} is too hungry to help. You roll up your sleeves and wade in."
                : "You roll up your sleeves and wade in.";
        c.JumperDay = 0;
        if (won)
        {
            int dropped = 10 + rng.Next(30);
            c.MoneyCents += dropped;
            c.JumpersBeaten++;
            c.Fatigue = Math.Min(100, c.Fatigue + 15);
            return (true, $"{opening} The {who} goes down in a heap, seeing nothing, then scrambles up and runs for the hills, dropping {Chores.Money(dropped)}. Your claim is safe.");
        }
        var lost = Take(c);
        c.Fatigue = 60;
        var passed = Chores.Pass(c, 120);
        return (false, $"{opening} The {who} lands a good one. Little birds circle your head, and everything goes soft.{lost}{passed}");
    }

    public static string GiveUp(Character c)
    {
        c.JumperDay = 0;
        return "You keep your distance and let them take what they will." + Take(c);
    }

    /// <summary>What a jumper gets: the gold in her poke and half the money in her pockets.</summary>
    private static string Take(Character c)
    {
        int grains = c.GoldGrains, cents = c.MoneyCents / 2;
        if (grains > 0) Rules.EmptyPoke(c);
        c.MoneyCents -= cents;
        if (grains == 0 && cents == 0) return " There was nothing to steal.";
        var said = $" They took {(grains > 0 ? "the gold in your poke" : "")}{(grains > 0 && cents > 0 ? " and " : "")}{(cents > 0 ? Chores.Money(cents) : "")}.";
        return c.HasStrongbox && (c.BoxCents > 0 || c.BoxGold > 0) ? said + " Your strongbox is untouched." : said;
    }

    private static string Capital(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    // ---- What she can do to guard herself

    public static string BuyStrongbox(Character c)
    {
        int cost = News.Cost(c, StrongboxCents);
        if (c.HasStrongbox) return "You have a strongbox already.";
        if (c.MoneyCents < cost) return $"An iron strongbox costs {Chores.Money(cost)}.";
        c.MoneyCents -= cost;
        c.HasStrongbox = true;
        return $"You buy an iron strongbox for {Chores.Money(cost)}, and Hattie's boy carts it to your cabin. {Capacity}.";
    }

    // The strongbox holds money and gold, and nothing else.

    public static string Holds(Character c)
    {
        if (c.BoxCents == 0 && c.BoxGold == 0) return "It is empty";
        var parts = new List<string>();
        if (c.BoxCents > 0) parts.Add(Chores.Money(c.BoxCents));
        if (c.BoxGold > 0) parts.Add(Rules.SpokenGold(c.BoxGold));
        return "It holds " + string.Join(" and ", parts);
    }

    /// <summary>A small iron box: plenty of room, but not endless. The limits are a game choice.</summary>
    public const int BoxCentsMax = 50000, BoxGoldMax = 3000;

    public static string Capacity =>
        $"It takes only money and gold, up to {Chores.Money(BoxCentsMax)} in coin and {Rules.SpokenGold(BoxGoldMax)}";

    public static int MoneyRoom(Character c) => Math.Max(0, BoxCentsMax - c.BoxCents);
    public static int GoldRoom(Character c) => Math.Max(0, BoxGoldMax - c.BoxGold);

    public static string PutMoney(Character c, int cents)
    {
        if (MoneyRoom(c) <= 0) return $"Your strongbox holds all the coin it can, {Chores.Money(BoxCentsMax)}.";
        cents = Math.Min(Math.Min(cents, c.MoneyCents), MoneyRoom(c));
        if (cents <= 0) return "You have no money to put away.";
        c.MoneyCents -= cents;
        c.BoxCents += cents;
        return $"You lock {Chores.Money(cents)} in your strongbox. {Holds(c)}.";
    }

    public static string TakeMoney(Character c, int cents)
    {
        cents = Math.Min(cents, c.BoxCents);
        if (cents <= 0) return "There is no money in your strongbox.";
        c.BoxCents -= cents;
        c.MoneyCents += cents;
        return $"You take {Chores.Money(cents)} from your strongbox. {Holds(c)}.";
    }

    /// <summary>What it could still take, said each time she is at the box.</summary>
    public static string RoomLeft(Character c) =>
        $"There is room for {Chores.Money(MoneyRoom(c))} more in coin, and {Say.Count(GoldRoom(c), "more grain")} of gold";

    /// <summary>Gold from her poke goes in: all of it, or as many grains as she chooses.</summary>
    public static string PutGold(Character c, int most = int.MaxValue)
    {
        if (c.GoldGrains <= 0) return "Your poke is empty.";
        if (GoldRoom(c) <= 0) return $"Your strongbox holds all the gold it can, {Rules.SpokenGold(BoxGoldMax)}.";
        int grains = Math.Min(Math.Min(most, c.GoldGrains), GoldRoom(c)), left = c.GoldGrains - grains;
        if (grains <= 0) return "You keep your gold.";
        Rules.EmptyPoke(c);
        if (left > 0) Rules.AddGreedy(c, left);
        c.BoxGold += grains;
        var full = GoldRoom(c) - grains <= 0 && left > 0 ? $" The box is full, so {Rules.SpokenGold(left)} {(left == 1 ? "stays" : "stay")} in your poke." : "";
        return $"You pour {Rules.SpokenGold(grains)} into your strongbox.{full} {Holds(c)}.";
    }

    /// <summary>Gold comes out as far as her poke has room.</summary>
    public static string TakeGold(Character c, int most = int.MaxValue)
    {
        if (c.BoxGold <= 0) return "There is no gold in your strongbox.";
        int take = Math.Min(Math.Min(most, c.BoxGold), Rules.PokeRoom(c));
        if (take <= 0) return "Your poke is full.";
        c.BoxGold -= take;
        int before = c.GoldGrains;
        Rules.AddGreedy(c, take);
        return $"You put {Rules.SpokenGold(take)} in your poke.{Rules.BagNews(c, before)} {Holds(c)}.";
    }

    public static string BuildPen(Character c)
    {
        if (c.HasPen) return "The pen is already built.";
        if (c.CabinLogs < PenLogs) return $"A dog pen takes {Say.Count(PenLogs, "log")}, and you have {c.CabinLogs} stacked.";
        c.CabinLogs -= PenLogs;
        c.HasPen = true;
        c.Fatigue = Math.Min(100, c.Fatigue + 20);
        var passed = Chores.Pass(c, 180);
        return "You split rails and set posts. You have a sturdy dog pen beside the cabin." + passed;
    }

    public static string BuyPuppy(Character c)
    {
        int cost = News.Cost(c, PuppyCents);
        if (HasDog(c)) return "You have a dog already.";
        if (!c.HasPen) return "Hen says build the pup a pen first.";
        if (c.MoneyCents < cost) return $"Hen wants {Chores.Money(cost)} for the pup.";
        c.MoneyCents -= cost;
        c.DogDay = c.DogFedDay = c.Day;
        return $"Hen puts a wriggling pup in your arms for {Chores.Money(cost)}. It will be big enough to guard in {Say.Count(DogGrownDays, "day")}.";
    }
}

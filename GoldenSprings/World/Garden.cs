using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>A vegetable patch and berry bushes beside the cabin. Plant in spring or summer; winter takes the crop.</summary>
public static class Garden
{
    public const int DaysToRipen = 30, BerryDays = 60, BerryEvery = 10, BasketCents = 10, BasketRelief = 30;

    public const int PointsPerLevel = 15;

    public static int Level(Character c) => 1 + c.GardenPoints / PointsPerLevel;
    public static int Boost(Character c) => Math.Min(25, 5 * (Level(c) - 1));
    public static bool AutoUnlocked(Character c) => Boost(c) >= 25;

    /// <summary>Gardening is learned by doing it: once she has dug a plot, it is one of her skills.</summary>
    public static bool Learned(Character c) => c.GardenDug || c.GardenPoints > 0;

    /// <summary>Practice earns points. Returns the news of a new level, or "".</summary>
    private static string Earn(Character c, int points)
    {
        int before = Level(c);
        c.GardenPoints += points;
        int now = Level(c);
        if (now == before) return "";
        var said = $" Your gardening is now level {now}.";
        if (now <= 6) said += AutoUnlocked(c)
            ? " Your gardening boost has reached 25 percent, and you have unlocked auto tend."
            : $" Your gardening boost is now {Boost(c)} percent, so your harvests grow bigger.";
        return said;
    }

    public static string Status(Character c) =>
        $"Gardening, level {Level(c)}, boost {Boost(c)} percent{(AutoUnlocked(c) ? ", auto tend unlocked, choose it in your garden" : "")}. " +
        $"{Say.Count(PointsPerLevel - c.GardenPoints % PointsPerLevel, "more point")} to the next level.";

    /// <summary>Everything the garden needs today, in one go: pick, plant, set out berries and water.</summary>
    public static string Auto(Character c)
    {
        var done = new List<string>();
        if (!c.GardenDug) return "Dig the plot first.";
        if ((Ripe(c) || BerriesRipe(c)) && !c.SleepPending) done.Add(Harvest(c));
        if (!Growing(c) && c.SeedPapers > 0 && Weather.SeasonNow(c) is Weather.Season.Spring or Weather.Season.Summer && !c.SleepPending) done.Add(Plant(c));
        if (c.BerryDay == 0 && !Winter(c) && !c.SleepPending) done.Add(PlantBerries(c));
        if (Growing(c) && c.WateredDay != c.Day && !Weather.Wet(Weather.Today(c)) && !c.SleepPending) done.Add(Water(c));
        return done.Count == 0 ? "Your garden needs nothing from you today." : string.Join(" ", done);
    }

    public static bool Growing(Character c) => c.PlantedDay > 0;
    public static bool Ripe(Character c) => Growing(c) && c.Day - c.PlantedDay >= DaysToRipen;
    private static bool Winter(Character c) => Weather.SeasonNow(c) == Weather.Season.Winter;
    public static bool BerriesRipe(Character c) =>
        c.BerryDay > 0 && c.Day - c.BerryDay >= BerryDays && c.Day - c.BerryPickedDay >= BerryEvery
        && Weather.SeasonNow(c) is Weather.Season.Summer or Weather.Season.Fall;

    public static string Check(Character c)
    {
        var said = !c.GardenDug ? "The ground beside your cabin is bare sod."
            : Winter(c) ? "Your garden sleeps under the winter."
            : Ripe(c) ? "Your vegetables are ready to pick."
            : Growing(c) ? $"Your vegetables are growing. About {Say.Count(DaysToRipen - (c.Day - c.PlantedDay), "day")} to go."
            : "Your plot is dug and waiting for seed.";
        if (c.BerryDay > 0) said += BerriesRipe(c) ? " The berries are ripe." : " Your berry bushes are coming along.";
        return $"{said} You have {Say.Count(c.Produce, "basket")} of food put by.";
    }

    public static string Dig(Character c)
    {
        if (c.GardenDug) return "The plot is already dug.";
        if (!Storage.Owns(c, Gear.Hoe)) return "You need a garden hoe. Hattie sells one.";
        c.GardenDug = true;
        c.Fatigue = Math.Min(100, c.Fatigue + 20);
        var passed = Chores.Pass(c, 180);
        return "You break the sod, pull the roots and rake the soil fine. Your plot is dug." + Earn(c, 3) + passed;
    }

    public static string Plant(Character c)
    {
        if (!c.GardenDug) return "Dig the plot first.";
        if (Growing(c)) return "It is already planted.";
        if (Weather.SeasonNow(c) is Weather.Season.Fall or Weather.Season.Winter) return "It is too late in the year to plant. Wait for spring.";
        if (c.SeedPapers <= 0) return "You have no seed. Hattie sells it by the paper.";
        c.SeedPapers--;
        c.PlantedDay = c.Day;
        c.HadGarden = true;
        c.TimesWatered = 0;
        var passed = Chores.Pass(c, 60);
        return $"You drop beans, squash, greens and onions into the rows. They will be ready in {Say.Count(DaysToRipen, "day")}." + Earn(c, 3) + passed;
    }

    public static string Water(Character c)
    {
        if (!Growing(c)) return "There is nothing planted to water.";
        if (c.WateredDay == c.Day) return "You have watered today already.";
        if (Weather.Wet(Weather.Today(c))) return "The sky is watering it for you today.";
        c.WateredDay = c.Day;
        c.TimesWatered++;
        var passed = Chores.Pass(c, 20);
        return "You carry buckets from the creek and give each row a drink." + Earn(c, 1) + passed;
    }

    public static string Harvest(Character c)
    {
        if (!Ripe(c) && !BerriesRipe(c)) return "Nothing is ready to pick.";
        int got = 0;
        if (Ripe(c))
        {
            got += 4 + Math.Min(4, c.TimesWatered / 4);
            c.PlantedDay = 0;
        }
        if (BerriesRipe(c))
        {
            got += 2;
            c.BerryPickedDay = c.Day;
        }
        c.GardenExtra += got * Boost(c);
        got += c.GardenExtra / 100;
        c.GardenExtra %= 100;
        c.Produce += got;
        var passed = Chores.Pass(c, 60);
        return $"You fill {Say.Count(got, "basket")}. You now have {Say.Count(c.Produce, "basket")} put by." + Earn(c, 4) + passed;
    }

    public static string PlantBerries(Character c)
    {
        if (c.BerryDay > 0) return "Your berry bushes are already in.";
        if (!c.GardenDug) return "Dig the plot first.";
        if (Winter(c)) return "The ground is too cold for new bushes.";
        c.BerryDay = c.Day;
        var passed = Chores.Pass(c, 60);
        return "You dig wild berry canes from the creek bank and set them along the edge of the plot. They will bear in about two months." + Earn(c, 2) + passed;
    }

    public static string Eat(Character c)
    {
        if (c.Produce <= 0) return "You have no food put by.";
        if (c.Hunger <= 0) return "You are not hungry.";
        c.Produce--;
        c.Hunger = Math.Max(0, c.Hunger - BasketRelief);
        return $"You eat your own vegetables and berries. {Say.Count(c.Produce, "basket")} left.";
    }

    public static int SellPrice(Character c) => c.Produce * News.Cost(c, BasketCents);

    public static string Sell(Character c)
    {
        if (c.Produce <= 0) return "You have no food to sell.";
        int n = c.Produce, pay = SellPrice(c);
        c.MoneyCents += pay;
        c.Produce = 0;
        return $"Hattie takes {Say.Count(n, "basket")} and pays you {Chores.Money(pay)}.";
    }

    /// <summary>What the morning brings to the garden.</summary>
    public static string Morning(Character c)
    {
        if (Growing(c) && Winter(c))
        {
            c.PlantedDay = 0;
            return "Winter has taken what was left in your garden.";
        }
        if (Growing(c) && c.Day - c.PlantedDay == DaysToRipen) return "Your vegetables are ready to pick.";
        return "";
    }
}

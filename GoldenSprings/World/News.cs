using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// Word of the gold gets out, and prices follow. A traveler brings the news in mid May, Hen Pike passes it on, and a week
/// after the traveler Hattie Mercer says why her prices are going up. Nothing gets dearer before Hattie has said so.
/// </summary>
public static class News
{
    /// <summary>Day 40 is May 12, 1848, when word of the gold was shouted through San Francisco.</summary>
    public const int TravelerDay = 40, HenWaits = 2, HattieWaits = 7;

    public const int FirstRise = 20, StepRise = 10, StepDays = 14, MostRise = 50;

    /// <summary>True once, when the traveler should stop her.</summary>
    public static bool Traveler(Character c)
    {
        if (c.TravelerDay > 0 || c.Day < TravelerDay) return false;
        c.TravelerDay = c.Day;
        return true;
    }

    /// <summary>True once, when Hen has had time to hear it.</summary>
    public static bool Hen(Character c)
    {
        if (c.HenToldGold || c.TravelerDay == 0 || c.Day < c.TravelerDay + HenWaits) return false;
        c.HenToldGold = true;
        return true;
    }

    /// <summary>True once, a week after the traveler. Prices start rising from this day.</summary>
    public static bool Hattie(Character c)
    {
        if (c.PriceRiseDay > 0 || c.TravelerDay == 0 || c.Day < c.TravelerDay + HattieWaits) return false;
        c.PriceRiseDay = c.Day;
        return true;
    }

    /// <summary>How much dearer Hattie's goods are for the gold rush, in percent. It creeps up every two weeks.</summary>
    public static int Rise(Character c) => c.PriceRiseDay == 0 ? 0
        : Math.Min(MostRise, FirstRise + StepRise * ((c.Day - c.PriceRiseDay) / StepDays));

    /// <summary>Meals, beds, wages and the like go up with everything else, though winter freight doesn't touch them.</summary>
    public static int Cost(Character c, int cents) => (cents * (100 + Rise(c)) + 50) / 100;

    /// <summary>What Hattie asks today: the gold rush rise, then anything the winter adds.</summary>
    public static int Price(Character c, int cents) => Weather.Price(c, Cost(c, cents));
}

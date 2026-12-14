using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>A woman who left home expecting has her baby in Golden Springs. Widow Bell helps, and nobody is ever lost.</summary>
public static class Family
{
    public const int DueDay = 60, HeavyDay = 40;
    public const int LateHunger = 5, LateFatigue = 1;

    public static bool Expecting(Character c) => !c.BabyBorn && (c.Gender == Gender.Female && c.LeftHomeBecause == "with-child" || c.ExpectingSince > 0);

    /// <summary>Carrying the baby herself, rather than waiting on a wife who is.</summary>
    public static bool Carrying(Character c) => Expecting(c) && c.Gender == Gender.Female;

    /// <summary>Days counted from the start of the game for a woman who arrived expecting, or from the news.</summary>
    private static int Since(Character c) => c.ExpectingSince;

    /// <summary>The last weeks, when she tires and hungers sooner.</summary>
    public static bool Heavy(Character c) => Carrying(c) && c.Day - Since(c) >= HeavyDay;

    public static string Status(Character c)
    {
        if (c.BabyBorn) return $"You have a baby {(c.BabyIsGirl ? "girl" : "boy")}{(c.BabyName.Length > 0 ? ", " + c.BabyName : "")}. Widow Bell minds {(c.BabyIsGirl ? "her" : "him")} while you work.";
        if (!Expecting(c)) return "";
        int days = Math.Max(1, Since(c) + DueDay - c.Day);
        return $"{(Carrying(c) ? "You are" : $"{World.Sweetheart.Of(c)?.First} is")} expecting. The baby is due in about {Say.Count(days, "day")}.";
    }

    /// <summary>What the morning brings, if anything.</summary>
    public static string Morning(Character c, Random rng)
    {
        if (!Expecting(c)) return "";
        int day = c.Day - Since(c);
        if (day >= DueDay)
        {
            c.BabyBorn = true;
            c.BabyIsGirl = rng.Next(2) == 0;
            var child = c.BabyIsGirl ? "girl" : "boy";
            if (!(c.Gender == Gender.Female))
                return $"In the night {World.Sweetheart.Of(c)?.First}'s time came. Widow Bell shooed you outside, and by morning you are holding a healthy baby {child}.";
            c.Fatigue = 40;
            return $"In the night your time came. Widow Bell came with hot water and clean cloths, and by morning you are holding a healthy baby {(c.BabyIsGirl ? "girl" : "boy")}.";
        }
        return !Carrying(c) ? "" : day switch
        {
            20 => "You feel the baby move for the first time.",
            HeavyDay => "You are big with the baby now. You will tire and get hungry sooner.",
            DueDay - 5 => "The baby could come any day now. Widow Bell says to send for her.",
            _ => "",
        };
    }
}

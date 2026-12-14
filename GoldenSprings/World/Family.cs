using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>A woman who left home expecting has her baby in Golden Springs. Widow Bell helps, and nobody is ever lost.</summary>
public static class Family
{
    public const int DueDay = 60, HeavyDay = 40;
    public const int LateHunger = 5, LateFatigue = 1;

    public static bool Expecting(Character c) => c.Gender == Gender.Female && c.LeftHomeBecause == "with-child" && !c.BabyBorn;

    /// <summary>The last weeks, when she tires and hungers sooner.</summary>
    public static bool Heavy(Character c) => Expecting(c) && c.Day >= HeavyDay;

    public static string Status(Character c)
    {
        if (c.BabyBorn) return $"You have a baby {(c.BabyIsGirl ? "girl" : "boy")}{(c.BabyName.Length > 0 ? ", " + c.BabyName : "")}. Widow Bell minds {(c.BabyIsGirl ? "her" : "him")} while you work.";
        if (!Expecting(c)) return "";
        int days = Math.Max(1, DueDay - c.Day);
        return $"You are expecting. The baby is due in about {Say.Count(days, "day")}.";
    }

    /// <summary>What the morning brings, if anything.</summary>
    public static string Morning(Character c, Random rng)
    {
        if (!Expecting(c)) return "";
        if (c.Day >= DueDay)
        {
            c.BabyBorn = true;
            c.BabyIsGirl = rng.Next(2) == 0;
            c.Fatigue = 40;
            return $"In the night your time came. Widow Bell came with hot water and clean cloths, and by morning you are holding a healthy baby {(c.BabyIsGirl ? "girl" : "boy")}.";
        }
        return c.Day switch
        {
            20 => "You feel the baby move for the first time.",
            HeavyDay => "You are big with the baby now. You will tire and get hungry sooner.",
            DueDay - 5 => "The baby could come any day now. Widow Bell says to send for her.",
            _ => "",
        };
    }
}

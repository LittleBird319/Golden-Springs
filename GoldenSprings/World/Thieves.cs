using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// Night thieves, who only trouble someone sleeping rough. They go through her pockets, never the poke she sleeps on
/// or the strongbox, and a grown dog sees them off.
/// </summary>
public static class Thieves
{
    public const int FirstDay = 10, OneIn = 8;

    /// <summary>What happened in the night, if anything. Called as she wakes from sleeping rough.</summary>
    public static string Night(Character c, Random rng)
    {
        if (c.Day < FirstDay || rng.Next(OneIn) != 0) return "";
        var who = rng.Next(2) == 0 ? "woman" : "man";
        if (Jumpers.DogGrown(c))
        {
            c.ThiefDay = c.Day;
            c.ThiefTook = 0;
            return $"In the night a thieving {who} crept up on your blankets. {(c.DogName.Length > 0 ? c.DogName : "Your dog")} woke barking and chased the {who} off. Nothing is missing.";
        }
        int cents = c.MoneyCents / 2;
        if (cents == 0) return "";
        c.MoneyCents -= cents;
        c.ThiefDay = c.Day;
        c.ThiefTook = cents;
        return $"In the night a thieving {who} went through your pockets and took {Chores.Money(cents)}.{(c.GoldGrains > 0 ? " The gold poke you slept on is safe." : "")}";
    }
}

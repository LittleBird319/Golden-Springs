using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>Jobs that take a stretch of game time.</summary>
public static class Chores
{
    /// <summary>Lets game time pass while she does something. Returns anything the clock had to say, with a leading space.</summary>
    public static string Pass(Character c, int minutes)
    {
        var passed = new List<string>();
        for (int i = 0; i < minutes * Rules.SecondsPerDay / 960; i++)
            if (Rules.PassASecond(c) is { Length: > 0 } note) passed.Add(note);
        return passed.Count > 0 ? " " + string.Join(" ", passed) : "";
    }

    public static string Money(int cents) => Opening.OpeningContent.SpokenMoney(cents);
}

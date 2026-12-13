using GoldenSprings.Characters;
using GoldenSprings.Opening;

namespace GoldenSprings.World;

/// <summary>Becky's goals, one at a time. G reads the current one.</summary>
public static class Goals
{
    private sealed record Goal(string Text, Func<Character, bool> Done);

    private static readonly Goal[] Steps =
    {
        new("Earn your first dollar by selling gold at the assayer's office.", c => c.EarnedCents >= 100),
        new("Buy a tin gold pan of your own at Hattie Mercer's general store.", c => Storage.Owns(c, Gear.TinPan)),
        new($"Save {OpeningContent.SpokenMoney(Gear.ClaimCents)} and stake a claim with Ezra Penny at the assayer's office.", c => Gear.Has(c, Gear.Claim)),
        new("Work your claim until you have earned fifty dollars from gold.", c => c.EarnedCents >= 5000),
    };

    public static string Current(Character c)
    {
        Advance(c);
        return c.GoalStage >= Steps.Length
            ? "You have finished every goal for now. More are coming."
            : $"Your goal: {Steps[c.GoalStage].Text}";
    }

    /// <summary>Moves on past any finished goals. Returns what to say, or an empty string if nothing changed.</summary>
    public static string Advance(Character c)
    {
        var done = new List<string>();
        while (c.GoalStage < Steps.Length && Steps[c.GoalStage].Done(c))
        {
            done.Add(Steps[c.GoalStage].Text);
            c.GoalStage++;
        }
        if (done.Count == 0) return "";
        var next = c.GoalStage >= Steps.Length ? "You have finished every goal for now." : $"New goal: {Steps[c.GoalStage].Text}";
        return $"Goal complete. {next}";
    }
}

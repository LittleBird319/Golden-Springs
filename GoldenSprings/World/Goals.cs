using GoldenSprings.Characters;
using GoldenSprings.Opening;

namespace GoldenSprings.World;

/// <summary>Becky's goals, one at a time. G reads the current one.</summary>
public static class Goals
{
    private sealed record Goal(string Text, Func<Character, bool> Done, string Did, Func<Character, bool>? Only = null)
    {
        public bool Applies(Character c) => Only?.Invoke(c) ?? true;
        public bool Settled(Character c) => !Applies(c) || Done(c);
    }

    private static readonly Goal[] Steps =
    {
        new("Earn your first dollar by selling gold at the assayer's office.", c => c.EarnedCents >= 100, "Earned your first dollar."),
        new("Buy a tin gold pan of your own at Hattie Mercer's general store.", c => Storage.Owns(c, Gear.TinPan), "Bought a pan of your own."),
        new($"Save {OpeningContent.SpokenMoney(Gear.ClaimCents)} and stake a claim with Ezra Penny at the assayer's office.", c => Gear.Has(c, Gear.Claim), "Staked your claim."),
        new("Get ready for the baby: buy diaper cloth, pins, a wash tub and soap at the general store.", Baby.HasSupplies, "Got supplies for the baby.", Baby.Applies),
        new("Buy a felling axe at the general store, and ask Dusty to show you how to swing it.", c => c.Skills.Contains(Rules.WoodcuttingSkill) || c.HasCabin, "Learned to chop wood."),
        new($"Reach panning level {Homestead.CabinLevel} and raise a cabin of your own on your site. It takes {Homestead.CabinLogsNeeded} stacked logs and a sack of cabin nails from the general store.", c => c.HasCabin, "Raised your cabin."),
        new($"Build a bed in your cabin. It takes {Say.Count(Homestead.BunkLogs, "log")} and a paper of bed nails.", c => c.HasBunk, "Built a bed."),
        new($"Reach panning level {Rules.MiningLevel} and buy a miner's pick, to work the rock face.", c => Storage.Owns(c, Gear.Pick), "Bought a miner's pick."),
        new($"Build a stable beside your cabin. It takes {Say.Count(Mule.StableLogs, "log")} and a sack of stable nails from the general store.", c => c.HasStable, "Built a stable."),
        new($"Save {OpeningContent.SpokenMoney(Mule.PriceCents)} and buy Tom Ashby's mule at the sawmill. Buy her a sack of oats at the general store.", c => c.HasMule, "Bought a mule."),
        new($"Build a chimney for your cabin, so you can have a fire. Stick and clay takes {Say.Count(Hearth.StickLogs, "log")}; stone takes {Say.Count(Hearth.StoneLogs, "log")} and {Say.Count(Hearth.StoneLoads, "load")} of stone.", c => c.Chimney != "", "Built a chimney."),
        new("Build a cradle for the baby in your cabin.", c => c.HasCradle, "Built a cradle.", Baby.Applies),
        new("Learn to sew: buy a needle and thread at the general store and finish a piece at your cabin or boarding house.", c => c.PiecesSewn > 0, "Learned to sew."),
        new("Plant a garden beside your cabin.", c => c.HadGarden, "Planted a garden."),
        new("Buy an iron strongbox at the general store to guard your money.", c => c.HasStrongbox, "Bought a strongbox."),
        new("Build a dog pen beside your cabin.", c => c.HasPen, "Built a dog pen."),
        new("Get a pup from Hen at the Golden Goose.", c => c.DogDay > 0, "Got a dog."),
        new($"Reach panning level {Workers.RockerLevel} and buy a rocker box, to wash more gravel at the creek.", c => Storage.Owns(c, Gear.RockerBox), "Bought a rocker box."),
        new($"Reach panning level {Gear.SatchelLevel} and buy a buckskin satchel at the general store, to carry more gold.", c => Storage.Owns(c, Gear.Satchel), "Bought a buckskin satchel."),
        new("Buy leather saddlebags for your mule at the general store.", c => Storage.Owns(c, Gear.Saddlebags), "Bought saddlebags."),
        new("Buy a tin coffee pot and green coffee beans at the general store, and boil coffee over your own fire.", c => c.CoffeeMade, "Made your own coffee."),
        new("Work your claim until you have earned fifty dollars from gold.", c => c.EarnedCents >= 5000, "Earned fifty dollars from gold."),
        new("Visit your sweetheart at the Golden Goose until the time is right to marry.", c => c.WeddingDay > 0, "Got engaged.", c => Sweetheart.Courting(c) || c.WeddingDay > 0),
    };

    public static string Current(Character c)
    {
        Advance(c);
        return c.GoalStage >= Steps.Length
            ? "You have finished every goal for now. More are coming."
            : $"Your goal: {Steps[c.GoalStage].Text}";
    }

    /// <summary>Shift+G: every goal already finished, whatever order it was done in.</summary>
    public static string Finished(Character c)
    {
        var did = Steps.Where(s => s.Applies(c) && s.Done(c)).Select(s => s.Did).ToList();
        return did.Count == 0
            ? "You haven't finished any goals yet."
            : $"You have finished {Say.Count(did.Count, "goal")}. {string.Join(" ", did)}";
    }

    /// <summary>Moves on past any finished goals. Returns what to say, or an empty string if nothing changed.</summary>
    public static string Advance(Character c)
    {
        // A goal added in an update may sit before where an older save had got to, so go back for it.
        int first = Array.FindIndex(Steps, s => !s.Settled(c));
        if (first >= 0 && first < c.GoalStage) c.GoalStage = first;
        var done = new List<string>();
        while (c.GoalStage < Steps.Length && Steps[c.GoalStage].Settled(c))
        {
            if (Steps[c.GoalStage].Applies(c)) done.Add(Steps[c.GoalStage].Text);
            c.GoalStage++;
        }
        if (done.Count == 0) return "";
        var next = c.GoalStage >= Steps.Length ? "You have finished every goal for now." : $"New goal: {Steps[c.GoalStage].Text}";
        return $"Goal complete. {next}";
    }
}

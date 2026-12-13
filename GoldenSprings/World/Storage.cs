using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>Putting things down and keeping them in cabin chests. Sizes are explained in docs/PRICES-1848.md.</summary>
public static class Storage
{
    public const int MaxChests = 2;
    public const double ChestLimitLb = 100;
    public const int ChestLogs = 2;

    /// <summary>Stands for one portion of bread and bacon, which is counted rather than listed.</summary>
    public const string Food = "provisions";

    /// <summary>Places where things can be set down and found again.</summary>
    public static bool CanSetDown(string? place) => place is Place.Creek or Place.Woodlot or Place.RockFace or Place.Cabin;

    public static readonly string[] Colors = { "red", "blue", "green", "yellow", "brown", "black", "white" };

    public static string Name(string id) => id == Food ? "bread and bacon" : Gear.ForSale.First(i => i.Id == id).Name.ToLowerInvariant();

    public static double Weight(string id) => id == Food ? Gear.ProvisionWeightLb : Gear.ForSale.First(i => i.Id == id).WeightLb;

    public static double Weight(Pile p) => p.Items.Sum(Weight) + p.Provisions * Gear.ProvisionWeightLb;

    public static bool IsEmpty(Pile p) => p.Items.Count == 0 && p.Provisions == 0;

    /// <summary>One entry for each thing in a pile, with the bread and bacon counted together.</summary>
    public static List<(string Id, string Label)> Contents(Pile p)
    {
        var list = p.Items.Select(id => (id, $"{Name(id)}, {Rules.SpokenPounds(Weight(id))}")).ToList();
        if (p.Provisions > 0)
            list.Add((Food, $"{Say.Count(p.Provisions, "portion")} of bread and bacon, {Rules.SpokenPounds(p.Provisions * Gear.ProvisionWeightLb)}"));
        return list;
    }

    /// <summary>True if the thing is hers, whether she carries it or has put it somewhere.</summary>
    public static bool Owns(Character c, string id) =>
        Gear.Has(c, id) || c.Chests.Any(x => x.Items.Contains(id)) || c.LeftAt.Values.Any(p => p.Items.Contains(id));

    public static string Label(Character c, Chest chest)
    {
        var name = chest.Name.Length > 0 ? chest.Name : $"Chest {c.Chests.IndexOf(chest) + 1}";
        return chest.Color.Length > 0 ? $"{name}, painted {chest.Color}" : name;
    }

    private static bool Remove(Character c, string id)
    {
        if (id == Food)
        {
            if (c.Provisions <= 0) return false;
            c.Provisions--;
            return true;
        }
        if (!c.Items.Remove(id)) return false;
        Rules.FixEquipped(c); // a tool put away is no longer in her hands
        return true;
    }

    private static void Add(Pile p, string id)
    {
        if (id == Food) p.Provisions++;
        else p.Items.Add(id);
    }

    public static string PutInChest(Character c, Chest chest, string id)
    {
        if (Weight(chest) + Weight(id) > ChestLimitLb) return $"{Label(c, chest)} is too full for that.";
        if (!Remove(c, id)) return "You aren't carrying that.";
        Add(chest, id);
        return id == Food ? "You put 1 portion of bread and bacon in the chest." : $"You put the {Name(id)} in the chest.";
    }

    public static string SetDown(Character c, string place, string id)
    {
        if (!Remove(c, id)) return "You aren't carrying that.";
        if (!c.LeftAt.TryGetValue(place, out var pile)) c.LeftAt[place] = pile = new Pile();
        Add(pile, id);
        return id == Food ? "You set down 1 portion of bread and bacon." : $"You set down the {Name(id)}.";
    }

    /// <summary>Takes one thing out of a chest, or picks it up off the ground.</summary>
    public static string Take(Character c, Pile from, string id)
    {
        if (id == Food ? from.Provisions <= 0 : !from.Items.Contains(id)) return "That isn't there.";
        if (id == Food && c.Provisions >= Gear.MaxProvisions) return $"You can't carry more than {Say.Count(Gear.MaxProvisions, "portion")} of bread and bacon.";
        if (Rules.CarriedLb(c) + Weight(id) > Rules.CarryLimitLb(c)) return "That is too heavy for you to carry right now.";
        if (id == Food)
        {
            from.Provisions--;
            c.Provisions++;
            return "You take 1 portion of bread and bacon.";
        }
        from.Items.Remove(id);
        c.Items.Add(id);
        return $"You take the {Name(id)}.";
    }

    /// <summary>Why she can't build a chest yet, or "" if she can.</summary>
    public static string ChestBlocker(Character c)
    {
        if (!c.HasCabin) return "You need a cabin first.";
        if (c.Chests.Count >= MaxChests) return $"Your cabin has room for only {MaxChests} chests.";
        if (c.CabinLogs < ChestLogs) return $"A chest takes {Say.Count(ChestLogs, "log")} from your stack, and you have {c.CabinLogs} stacked.";
        if (!Gear.Has(c, Gear.ChestNails) && Owns(c, Gear.ChestNails)) return "Your paper of chest nails is where you put it. Bring it here.";
        if (!Gear.Has(c, Gear.ChestNails)) return $"You need a paper of chest nails. Hattie Mercer's general store sells them for {News.Price(c, 20)} cents.";
        return "";
    }

    public static string BuildChest(Character c)
    {
        c.CabinLogs -= ChestLogs;
        c.Items.Remove(Gear.ChestNails);
        c.Chests.Add(new Chest());
        c.Fatigue = Math.Min(100, c.Fatigue + 15);
        Rules.AddEffort(c, 2, 3);
        return "You split your logs into boards, smooth them, nail up a bottom, four sides and a lid, and hang the lid on leather hinges. You have a chest.";
    }
}

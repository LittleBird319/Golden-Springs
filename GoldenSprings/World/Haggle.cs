using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// Haggling over a price. Each try can win a better price or fall flat. Charm and Wits help her; each merchant has his or her own
/// stubbornness and the most they will ever give. Two failed tries and the merchant will not talk price again this visit.
/// Nothing is ever lost by haggling: the worst that happens is she settles at the price first named.
/// </summary>
public sealed class Haggle
{
    public sealed record Merchant(string Name, int Stubborn, int MaxSwingPercent, string[] Wins, string[] Losses, string Done);

    public static readonly Merchant Ezra = new("Ezra Penny", 20, 8,
        new[]
        {
            "Hm. Very well. I'll shade the price your way.",
            "Your gold runs a touch purer than I first thought.",
            "Honest weights, honest weights. All right, a little better.",
        },
        new[]
        {
            "The scale does not lie, and neither do I.",
            "The price is the price.",
        },
        "That is all I have to say about the price today.");

    /// <summary>Whoever will take a worked-out claim off her hands.</summary>
    public static readonly Merchant Buyer = new("The miner", 10, 40,
        new[] { "Oh, all right. There may be a little color left in her yet.", "You talk a good claim. I'll go higher." },
        new[] { "It's worked out, and we both know it.", "Not for that ground." },
        "That's my last word.");

    public static readonly Merchant Tom = new("Tom Ashby", 10, 15,
        new[]
        {
            "Ha! You drive a harder bargain than my mother did. All right, I'll go higher.",
            "That's a better stick than I thought. I'll add a little.",
            "Dusty never haggled this well. Here's a few cents more.",
        },
        new[]
        {
            "Nice try, but sawdust don't pay for itself.",
            "No, I reckon my price is fair.",
        },
        "No more haggling today. Off with you.");

    public static readonly Merchant Hattie = new("Hattie Mercer", 25, 12,
        new[]
        {
            "Well, sugar, I'll knock a little off.",
            "Only because you asked so politely. I'll lower it.",
            "You'll be the ruin of me. All right, I'll take something off.",
        },
        new[]
        {
            "I've got a store to run, sugar, not a charity.",
            "No, honey, that's my price.",
        },
        "And that's the end of haggling for today.");

    private readonly Merchant _m;
    private readonly bool _selling;
    private readonly Random _rng;

    /// <summary>The price first named.</summary>
    public int BaseCents { get; }

    /// <summary>The price on the table now.</summary>
    public int PriceCents { get; private set; }

    public int Tries { get; private set; }
    public int Failures { get; private set; }
    public bool Closed { get; private set; }

    public Merchant Who => _m;

    public Haggle(Merchant merchant, bool selling, int baseCents, Random? rng = null, int failures = 0)
    {
        Failures = failures;
        Closed = failures >= 2;
        _m = merchant;
        _selling = selling;
        BaseCents = PriceCents = baseCents;
        _rng = rng ?? Random.Shared;
    }

    /// <summary>Her chance of moving the price on a try, in percent.</summary>
    public int Chance(Character c)
    {
        var e = Rules.Effective(c);
        return Math.Clamp(30 + 3 * e.Charm + 2 * e.Wits - _m.Stubborn, 10, 85);
    }

    /// <summary>Whether there is anything left to win: the price is small, or the merchant has given all they will.</summary>
    public bool CanTry => !Closed && Tries < 4 && Gap > 0;

    private int Limit => Math.Max(1, BaseCents * _m.MaxSwingPercent / 100);

    private int Gap => _selling ? BaseCents + Limit - PriceCents : PriceCents - (BaseCents - Limit);

    /// <summary>One try at a better price. Returns what happened.</summary>
    public string Try(Character c)
    {
        Tries++;
        bool win = _rng.Next(100) < Chance(c);
        Rules.AddEffort(c, 3, win ? 3 : 1); // talking people round is practice for Charm
        if (win) Rules.AddEffort(c, 2, 1);
        if (win)
        {
            int step = Math.Max(1, BaseCents * _rng.Next(4, 9) / 100);
            step = Math.Min(step, Gap);
            PriceCents += _selling ? step : -step;
            return _m.Wins[_rng.Next(_m.Wins.Length)];
        }
        Failures++;
        if (Failures >= 2)
        {
            Closed = true;
            return _m.Losses[_rng.Next(_m.Losses.Length)] + " " + _m.Done;
        }
        return _m.Losses[_rng.Next(_m.Losses.Length)];
    }
}

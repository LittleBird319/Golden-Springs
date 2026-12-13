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
            "Ezra Penny squints at his scale, sighs, and shades the price your way.",
            "Ezra Penny taps the beam of the scale and allows that your gold runs a touch purer than he first thought.",
            "Ezra Penny mutters about honest weights, and then he adds a little to his offer.",
        },
        new[]
        {
            "Ezra Penny shakes his head. The scale does not lie, he says, and neither does he.",
            "Ezra Penny polishes his spectacles and says the price is the price.",
        },
        "Ezra Penny folds his hands. He has said all he is going to say about the price today.");

    public static readonly Merchant Tom = new("Tom Ashby", 10, 15,
        new[]
        {
            "Tom Ashby grins, spits in his palm, and says you drive a harder bargain than his mother did. He raises the price.",
            "Tom Ashby measures the log with his eye and allows it is a better stick than he thought. He adds a little.",
            "Tom Ashby laughs and says Dusty never haggled this well. He gives you a few cents more.",
        },
        new[]
        {
            "Tom Ashby chuckles and says nice try, but sawdust does not pay for itself.",
            "Tom Ashby scratches his chin and holds his price.",
        },
        "Tom Ashby waves you off with a grin. No more haggling today, he says.");

    public static readonly Merchant Hattie = new("Hattie Mercer", 25, 12,
        new[]
        {
            "Hattie Mercer purses her lips, looks you up and down, and knocks a little off the price.",
            "Hattie Mercer says she is only doing it because you came in so politely, and she lowers the price.",
            "Hattie Mercer sighs, says you will be the ruin of her, and takes something off.",
        },
        new[]
        {
            "Hattie Mercer folds her arms and says she has a store to run, not a charity.",
            "Hattie Mercer raises one eyebrow and holds her price.",
        },
        "Hattie Mercer turns back to her shelves. She is done haggling for today.");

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

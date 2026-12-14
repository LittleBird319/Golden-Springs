using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>The Golden Goose, Hen Pike's eating house: her welcome, her meals and her gossip.</summary>
public static class Goose
{
    public const string Sign = "The sign over the door shows a big golden goose sitting on a golden egg.";

    /// <summary>What Hen says as Becky comes in. The first visit also describes the sign.</summary>
    public static string Welcome(Character c)
    {
        if (c.Heard.Contains("hen-intro")) return VoiceLines.HenBack;
        c.Heard.Add("hen-intro");
        return $"{VoiceLines.HenIntro} {Sign}";
    }

    /// <summary>News about Becky comes first, each piece once. After that, Hen talks about the neighbors.</summary>
    public static string Gossip(Character c)
    {
        if (c.PanningNuggets > 0 && !c.Heard.Contains("hen-nugget"))
        {
            c.Heard.Add("hen-nugget");
            return VoiceLines.HenNugget;
        }
        if (c.SleptRough && !c.Heard.Contains("hen-rough"))
        {
            c.Heard.Add("hen-rough");
            return VoiceLines.HenRough;
        }
        if (!c.Heard.Contains("hen-ezra")) c.Heard.Add("hen-ezra");
        return VoiceLines.HenEzra;
    }
}

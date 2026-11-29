namespace GoldenSprings;

/// <summary>Words for numbers, so a count of one is never plural: "1 point", "2 points".</summary>
public static class Say
{
    /// <summary>"1 point" or "2 points". Pass the plural for words that need one, such as "day" and "days" or "loaf" and "loaves".</summary>
    public static string Count(int n, string singular, string? plural = null) =>
        n == 1 ? $"1 {singular}" : $"{n} {plural ?? singular + "s"}";
}

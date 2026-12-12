namespace GoldenSprings.Screens;

/// <summary>
/// The keys every list in the game shares: Up and Down, Home and End, and typing a letter to jump to the
/// next item that starts with it.
/// </summary>
public static class ListNavigator
{
    /// <summary>
    /// If the key is a letter that starts exactly one label, returns that label's position. A lone match
    /// means the player knows where they are going, so the list can act on it without waiting for Enter.
    /// </summary>
    public static int? OnlyMatch(Keys key, Keys modifiers, IReadOnlyList<string> labels)
    {
        if ((modifiers & (Keys.Control | Keys.Alt)) != 0 || key < Keys.A || key > Keys.Z) return null;
        char letter = (char)key;
        int found = -1;
        for (int i = 0; i < labels.Count; i++)
        {
            if (labels[i].Length == 0 || char.ToUpperInvariant(labels[i][0]) != letter) continue;
            if (found >= 0) return null;
            found = i;
        }
        return found >= 0 ? found : null;
    }

    public static bool StartsAny(Keys key, IEnumerable<string> labels) =>
        key >= Keys.A && key <= Keys.Z && labels.Any(l => l.Length > 0 && char.ToUpperInvariant(l[0]) == (char)key);

    /// <summary>Returns the new position, or null if the key isn't a list-navigation key.</summary>
    public static int? Move(Keys key, Keys modifiers, IReadOnlyList<string> labels, int index)
    {
        int n = labels.Count;
        if (n == 0 || (modifiers & (Keys.Control | Keys.Alt)) != 0) return null;

        switch (key)
        {
            case Keys.Down: return (index + 1) % n;
            case Keys.Up: return (index - 1 + n) % n;
            case Keys.Home: return 0;
            case Keys.End: return n - 1;
        }

        if (key >= Keys.A && key <= Keys.Z)
        {
            char letter = (char)key;
            for (int step = 1; step <= n; step++)
            {
                int candidate = (index + step) % n;
                var label = labels[candidate];
                if (label.Length > 0 && char.ToUpperInvariant(label[0]) == letter) return candidate;
            }
        }
        return null;
    }
}

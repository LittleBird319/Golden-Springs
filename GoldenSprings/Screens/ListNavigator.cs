namespace GoldenSprings.Screens;

/// <summary>
/// The keys every list in the game shares: Up and Down, Home and End, and typing a letter to jump to the
/// next item that starts with it.
/// </summary>
public static class ListNavigator
{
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

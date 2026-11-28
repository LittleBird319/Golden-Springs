namespace GoldenSprings.Screens;

/// <summary>A screen that can show its words in a window (Ctrl+R) for reading with a screen reader's own keys.</summary>
public interface IReadableScreen
{
    /// <summary>The text to show, or null to fall back to whatever was spoken last.</summary>
    string? ReadableText { get; }
}

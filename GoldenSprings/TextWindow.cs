namespace GoldenSprings;

/// <summary>A plain read-only text window. Screen reader navigation keys work in it; Escape closes it.</summary>
public sealed class TextWindow : Form
{
    public TextWindow(string title, string text)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        Width = 640;
        Height = 420;
        ShowInTaskbar = false;

        var box = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            WordWrap = false,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = Wrap(text),
            AccessibleName = title,
        };
        var close = new Button { Text = "Close", Dock = DockStyle.Bottom, DialogResult = DialogResult.OK };

        Controls.Add(box);
        Controls.Add(close);
        CancelButton = close;
        ActiveControl = box;
        Shown += (_, _) => box.Select(0, 0);
    }

    /// <summary>
    /// Breaks long lines into real lines. With the text box doing its own wrapping, a screen reader could read a line twice.
    /// </summary>
    private static string Wrap(string text, int width = 70)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Replace("\r\n", "\n").Split('\n'))
        {
            var rest = paragraph;
            while (rest.Length > width)
            {
                int cut = rest.LastIndexOf(' ', width);
                if (cut <= 0) cut = rest.IndexOf(' ', width);
                if (cut <= 0) break;
                lines.Add(rest[..cut]);
                rest = rest[(cut + 1)..];
            }
            lines.Add(rest);
        }
        return string.Join("\r\n", lines);
    }
}

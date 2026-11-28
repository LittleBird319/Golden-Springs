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
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n"),
            AccessibleName = title,
        };
        var close = new Button { Text = "Close", Dock = DockStyle.Bottom, DialogResult = DialogResult.OK };

        Controls.Add(box);
        Controls.Add(close);
        CancelButton = close;
        ActiveControl = box;
        Shown += (_, _) => box.Select(0, 0);
    }
}

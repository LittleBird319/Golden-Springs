namespace GoldenSprings;

/// <summary>The help menu: a list of topics. Enter opens the help page in the web browser at that heading, Escape closes the menu.</summary>
public sealed class HelpDialog : Form
{
    /// <summary>The help page's headings. An empty anchor is the top of the page, with its contents list.</summary>
    public static readonly (string Anchor, string Title, string Key)[] Topics =
    {
        ("", "Everything, with contents", "F1"),
        ("how-to-play", "How to play and keys", "F2"),
        ("read-me", "Read me", "F3"),
        ("whats-new", "What's new", "F4"),
    };

    /// <summary>The anchor of the topic chosen with Enter, or null if the menu was closed.</summary>
    public string? Chosen { get; private set; }

    public HelpDialog()
    {
        Text = "Help";
        StartPosition = FormStartPosition.CenterParent;
        Width = 480;
        Height = 300;
        ShowInTaskbar = false;
        KeyPreview = true;

        var list = new ListBox { Dock = DockStyle.Fill, AccessibleName = "Help topics" };
        foreach (var t in Topics) list.Items.Add($"{t.Title}, {t.Key}");
        list.SelectedIndex = 0;
        Controls.Add(list);
        ActiveControl = list;

        void Open()
        {
            if (list.SelectedIndex < 0) return;
            Chosen = Topics[list.SelectedIndex].Anchor;
            Close();
        }
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.Handled = e.SuppressKeyPress = true; Open(); }
        };
        list.DoubleClick += (_, _) => Open();
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { e.Handled = true; Close(); }
        };
    }
}

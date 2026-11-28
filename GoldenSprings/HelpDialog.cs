namespace GoldenSprings;

/// <summary>The help menu: a list of help files. Enter opens one in a reading window, Escape closes the menu.</summary>
public sealed class HelpDialog : Form
{
    public static readonly (string File, string Title, string Key)[] Topics =
    {
        ("help.txt", "How to play and keys", "F2"),
        ("readme.txt", "Read me", "F3"),
        ("whatsnew.txt", "What's new", "F4"),
    };

    public static string Load(string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Help", file);
        try { return File.ReadAllText(path); }
        catch (Exception) { return "This help file could not be found."; }
    }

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
            var t = Topics[list.SelectedIndex];
            using var window = new TextWindow(t.Title, Load(t.File));
            window.ShowDialog(this);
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

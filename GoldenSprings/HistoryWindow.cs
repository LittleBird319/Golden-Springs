namespace GoldenSprings;

/// <summary>
/// Everything the game has said this session, one message to a line, newest first. Each message is a single list item, so a
/// screen reader reads it whole and never starts in the middle of a sentence. Enter or Ctrl+C copies the message you are on
/// to the clipboard, and Ctrl+Shift+C copies the whole history. Escape closes it.
/// </summary>
public sealed class HistoryWindow : Form
{
    public HistoryWindow(IReadOnlyList<string> oldestFirst, Action<string> say)
    {
        Text = "History, newest first";
        StartPosition = FormStartPosition.CenterParent;
        Width = 640;
        Height = 420;
        ShowInTaskbar = false;
        KeyPreview = true;

        var list = new ListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            HorizontalScrollbar = true,
            AccessibleName = "History, newest first. Enter copies the message to the clipboard",
        };
        foreach (var message in oldestFirst.Reverse()) list.Items.Add(message.Replace("\r", " ").Replace("\n", " "));
        if (list.Items.Count > 0) list.SelectedIndex = 0;
        var close = new Button { Text = "Close", Dock = DockStyle.Bottom, DialogResult = DialogResult.OK };
        Controls.Add(list);
        Controls.Add(close);
        CancelButton = close;
        ActiveControl = list;

        void Copy(string text, string said)
        {
            try
            {
                Clipboard.SetText(text);
                say(said);
            }
            catch (Exception)
            {
                say("The clipboard is busy. Please try again.");
            }
        }

        list.KeyDown += (_, e) =>
        {
            if (e.Control && e.Shift && e.KeyCode == Keys.C)
            {
                e.Handled = e.SuppressKeyPress = true;
                Copy(string.Join("\r\n\r\n", oldestFirst), "Copied the whole history to the clipboard.");
            }
            else if ((e.KeyCode == Keys.Enter || (e.Control && e.KeyCode == Keys.C)) && list.SelectedItem is string message)
            {
                e.Handled = e.SuppressKeyPress = true;
                Copy(message, "Copied to the clipboard.");
            }
        };
    }
}

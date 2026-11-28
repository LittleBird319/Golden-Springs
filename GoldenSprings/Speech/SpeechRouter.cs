using System.Diagnostics;
using GoldenSprings.Saving;

namespace GoldenSprings.Speech;

/// <summary>
/// Chooses where the game's words go: JAWS (directly), another screen reader (NVDA, Narrator and others,
/// through Windows UI Automation), or the Windows voice. The player's Speech output setting decides;
/// Automatic uses a running screen reader and falls back to the Windows voice.
/// </summary>
public sealed class SpeechRouter : ISpeech, IDisposable
{
    private readonly Settings _settings;
    private readonly Form _window;
    private readonly SapiSpeech _sapi = new();
    private object? _jaws;
    private bool _jawsFailed;
    private DateTime _lastDetect = DateTime.MinValue;
    private string? _detected;

    public SpeechRouter(Settings settings, Form window)
    {
        _settings = settings;
        _window = window;
    }

    /// <summary>Plain words for the settings screen: what is speaking right now.</summary>
    public string Describe()
    {
        var reader = DetectedReader();
        return _settings.SpeechOutput switch
        {
            SpeechOutput.WindowsVoice => "Windows voice",
            SpeechOutput.ScreenReader => reader != null ? $"screen reader, {reader}" : "screen reader, but none is running, so the Windows voice is used",
            _ => reader != null ? $"automatic, using {reader}" : "automatic, using the Windows voice because no screen reader is running",
        };
    }

    public void Speak(string text, bool interrupt = true)
    {
        if (UseScreenReader()) SendToScreenReader(text, interrupt);
        else _sapi.Speak(text, interrupt);
    }

    public void Stop()
    {
        _sapi.Stop();
        if (_jaws != null) OnWindow(() => { try { ((dynamic)_jaws).StopSpeech(); } catch (Exception) { } });
    }

    public async Task SpeakAndWaitAsync(string text)
    {
        if (!UseScreenReader())
        {
            await _sapi.SpeakAndWaitAsync(text);
            return;
        }
        SendToScreenReader(text, true);
        // A screen reader doesn't tell us when it has finished, so wait about as long as it takes to say it.
        await Task.Delay(Math.Clamp(text.Length * 70, 1000, 20000));
    }

    private bool UseScreenReader() => _settings.SpeechOutput switch
    {
        SpeechOutput.WindowsVoice => false,
        _ => DetectedReader() != null,
    };

    private string? DetectedReader()
    {
        if (DateTime.UtcNow - _lastDetect < TimeSpan.FromSeconds(3)) return _detected;
        _lastDetect = DateTime.UtcNow;
        _detected =
            Running("jfw") ? "JAWS" :
            Running("nvda") ? "NVDA" :
            Running("Narrator") ? "Narrator" :
            Running("zdsr") || Running("SaWin") || Running("fsx") ? "your screen reader" :
            null;
        return _detected;
    }

    private static bool Running(string processName)
    {
        try
        {
            var found = Process.GetProcessesByName(processName);
            foreach (var p in found) p.Dispose();
            return found.Length > 0;
        }
        catch (Exception) { return false; }
    }

    private void SendToScreenReader(string text, bool interrupt) => OnWindow(() =>
    {
        if (_detected == "JAWS" && TryJaws(text, interrupt)) return;
        // Every other screen reader listens for UI Automation notifications from the game window.
        try
        {
            _window.AccessibilityObject.RaiseAutomationNotification(
                System.Windows.Forms.Automation.AutomationNotificationKind.Other,
                interrupt
                    ? System.Windows.Forms.Automation.AutomationNotificationProcessing.ImportantMostRecent
                    : System.Windows.Forms.Automation.AutomationNotificationProcessing.ImportantAll,
                text);
        }
        catch (Exception)
        {
            _sapi.Speak(text, interrupt); // never leave the player in silence
        }
    });

    private bool TryJaws(string text, bool interrupt)
    {
        if (_jawsFailed) return false;
        try
        {
            if (_jaws == null)
            {
                var type = Type.GetTypeFromProgID("FreedomSci.JawsApi");
                if (type == null) { _jawsFailed = true; return false; }
                _jaws = Activator.CreateInstance(type);
            }
            ((dynamic)_jaws!).SayString(text, interrupt);
            return true;
        }
        catch (Exception)
        {
            _jaws = null; // JAWS may have been restarted; try again next time, then fall through to UIA
            return false;
        }
    }

    /// <summary>Screen reader calls are made on the window's own thread, which COM and UI Automation expect.</summary>
    private void OnWindow(Action action)
    {
        if (!_window.IsHandleCreated || _window.IsDisposed) return;
        if (_window.InvokeRequired) _window.BeginInvoke(action);
        else action();
    }

    public void Dispose() => _sapi.Dispose();
}

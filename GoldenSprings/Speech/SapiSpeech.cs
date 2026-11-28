using System.Speech.Synthesis;

namespace GoldenSprings.Speech;

/// <summary>Speaks with the Windows voice (SAPI). Placeholder until screen reader support is added.</summary>
public sealed class SapiSpeech : ISpeech, IDisposable
{
    private readonly SpeechSynthesizer _synth = new();

    public void Speak(string text, bool interrupt = true)
    {
        if (interrupt) _synth.SpeakAsyncCancelAll();
        _synth.SpeakAsync(text);
    }

    public void Stop() => _synth.SpeakAsyncCancelAll();

    public async Task SpeakAndWaitAsync(string text)
    {
        _synth.SpeakAsyncCancelAll();
        var done = new TaskCompletionSource();
        Prompt? mine = null;
        EventHandler<SpeakCompletedEventArgs>? handler = null;
        handler = (_, e) =>
        {
            // Prompts cancelled a moment ago also report completion; only ours counts.
            if (mine != null && e.Prompt == mine)
            {
                _synth.SpeakCompleted -= handler;
                done.TrySetResult();
            }
        };
        _synth.SpeakCompleted += handler;
        mine = _synth.SpeakAsync(text);
        // Safety net so a stuck voice can never hold the game open forever.
        await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(20)));
    }

    public void Dispose() => _synth.Dispose();
}

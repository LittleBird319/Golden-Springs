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

    public void Dispose() => _synth.Dispose();
}

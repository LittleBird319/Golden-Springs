namespace GoldenSprings.Speech;

/// <summary>Anything that can speak text. A screen reader backend can be added later.</summary>
public interface ISpeech
{
    void Speak(string text, bool interrupt = true);
    void Stop();
}

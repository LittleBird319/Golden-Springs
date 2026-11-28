using NAudio.Wave;

namespace GoldenSprings.Audio;

/// <summary>Plays short sound effects from the Sounds folder next to the game.</summary>
public sealed class GameAudio : IDisposable
{
    private readonly string _folder = Path.Combine(AppContext.BaseDirectory, "Sounds");
    private WaveOutEvent? _output;
    private AudioFileReader? _reader;

    public bool Exists(string name) => File.Exists(Path.Combine(_folder, name + ".wav"));

    /// <summary>Starts the sound and returns how long it lasts (zero if it can't be played).</summary>
    public TimeSpan Play(string name)
    {
        var path = Path.Combine(_folder, name + ".wav");
        if (!File.Exists(path)) return TimeSpan.Zero;
        try
        {
            Stop();
            _reader = new AudioFileReader(path);
            _output = new WaveOutEvent();
            _output.Init(_reader);
            _output.Play();
            return _reader.TotalTime;
        }
        catch (Exception)
        {
            return TimeSpan.Zero; // no sound device or bad file: the game still works, just silent
        }
    }

    public void Stop()
    {
        _output?.Dispose();
        _reader?.Dispose();
        _output = null;
        _reader = null;
    }

    public void Dispose() => Stop();
}

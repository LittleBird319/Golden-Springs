using GoldenSprings.Saving;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace GoldenSprings.Audio;

/// <summary>
/// Plays sound effects and background music from the Sounds folder next to the game.
/// Effects and music each have their own volume (0 to 100) so nothing drowns out speech.
/// </summary>
public sealed class GameAudio : IDisposable
{
    private readonly string _folder = Path.Combine(AppContext.BaseDirectory, "Sounds");
    private readonly Settings _settings;
    private WaveOutEvent? _output;
    // The game and the thread that plays sounds one after another both start and stop effects, so they take turns.
    private readonly object _effect = new();
    private AudioFileReader? _reader;
    private WaveOutEvent? _musicOutput;
    private AudioFileReader? _musicReader;
    private WaveOutEvent? _ambOutput;
    private AudioFileReader? _ambReader;
    private string? _ambName;
    // A second background loop that plays with the first, like crickets under the snore at night.
    private WaveOutEvent? _layerOutput;
    private AudioFileReader? _layerReader;
    private string? _layerName;
    // Out on the street the creek has its own loop, so it never drops out when another place is nearer.
    private WaveOutEvent? _creekOutput;
    private AudioFileReader? _creekReader;
    private float _creekScale;
    private int _musicToken;
    private int _ambToken;
    private readonly List<(WaveOutEvent Output, AudioFileReader Reader)> _layers = new();

    public GameAudio(Settings settings) => _settings = settings;

    /// <summary>Where the scene is: -1 hard left, 0 centre, 1 hard right. Sounds that belong to a place in the scene use it.</summary>
    public float ScenePan { get; set; }

    /// <summary>Sets where the next finds sound: -1 left, 0 centre, 1 right.</summary>
    public void SetScenePan(float pan) => ScenePan = pan;

    private static bool IsPositional(string name) =>
        name is "find-nugget" or "find-flake" or "find-sand";

    /// <summary>Wraps a source so it sits left or right when panning is on; centre sounds are left alone.</summary>
    private ISampleProvider Place(ISampleProvider source, string name)
    {
        if (!_settings.SoundPanning || ScenePan == 0f || !IsPositional(name)) return source;
        var mono = source.WaveFormat.Channels == 1 ? source : new StereoToMonoSampleProvider(source);
        return new PanningSampleProvider(mono) { Pan = Math.Clamp(ScenePan, -1f, 1f) };
    }

    private string? Find(string name)
    {
        foreach (var ext in new[] { ".wav", ".mp3" })
        {
            var path = Path.Combine(_folder, name + ext);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    public bool EffectsOn => _settings.SoundsOn;
    public bool AmbienceOn => _settings.AmbienceOn;
    public bool MusicOn => _settings.MusicOn;

    /// <summary>Stops anything that has just been switched off.</summary>
    public void ApplyToggles()
    {
        if (!_settings.SoundsOn) Stop();
        if (!_settings.AmbienceOn) { StopAmbient(fade: false); StopAmbientLayer(fade: false); }
        if (!_settings.MusicOn) StopMusic(fade: false);
    }

    public bool Exists(string name) => Find(name) != null;

    /// <summary>How long a sound lasts, or zero if it can't be read.</summary>
    public TimeSpan LengthOf(string name)
    {
        if (Find(name) is not { } path) return TimeSpan.Zero;
        try
        {
            using var reader = new AudioFileReader(path);
            return reader.TotalTime;
        }
        catch (Exception) { return TimeSpan.Zero; }
    }

    /// <summary>Starts the sound effect and returns how long it lasts (zero if it can't be played).</summary>
    public TimeSpan Play(string name)
    {
        var path = Find(name);
        if (path == null || !_settings.SoundsOn) return TimeSpan.Zero;
        try
        {
            lock (_effect)
            {
                Stop();
                _reader = new AudioFileReader(path) { Volume = _settings.EffectsVolume / 100f };
                _output = new WaveOutEvent();
                _output.Init(Place(_reader, name).ToWaveProvider());
                _output.Play();
                return _reader.TotalTime;
            }
        }
        catch (Exception)
        {
            return TimeSpan.Zero; // no sound device or bad file: the game still works, just silent
        }
    }

    public void Stop()
    {
        lock (_effect)
        {
            var output = _output;
            var reader = _reader;
            _output = null;
            _reader = null;
            try { output?.Dispose(); reader?.Dispose(); }
            catch (Exception) { /* a sound that won't stop cleanly must never stop the game */ }
        }
        (WaveOutEvent Output, AudioFileReader Reader)[] layers;
        lock (_layers) { layers = _layers.ToArray(); _layers.Clear(); }
        foreach (var (output, reader) in layers)
        {
            try { output.Dispose(); reader.Dispose(); } catch (Exception) { /* already finished */ }
        }
    }

    /// <summary>
    /// Starts a sound on top of whatever else is playing instead of replacing it, so several sounds can be heard at once.
    /// Returns how long it lasts (zero if it can't be played).
    /// </summary>
    public TimeSpan PlayLayer(string name)
    {
        var path = Find(name);
        if (path == null || !_settings.SoundsOn) return TimeSpan.Zero;
        try
        {
            var reader = new AudioFileReader(path) { Volume = _settings.EffectsVolume / 100f };
            var output = new WaveOutEvent();
            output.Init(Place(reader, name).ToWaveProvider());
            var entry = (output, reader);
            lock (_layers) _layers.Add(entry);
            output.PlaybackStopped += (_, _) =>
            {
                lock (_layers) _layers.Remove(entry);
                try { output.Dispose(); reader.Dispose(); } catch (Exception) { /* already disposed */ }
            };
            output.Play();
            return reader.TotalTime;
        }
        catch (Exception)
        {
            return TimeSpan.Zero;
        }
    }

    /// <summary>
    /// A short sound that plays on its own and is never cut off by the sounds and speech that follow it, like a goose
    /// honking as a door opens. Returns how long it lasts (zero if it can't be played).
    /// </summary>
    public TimeSpan PlayKeep(string name)
    {
        var path = Find(name);
        if (path == null || !_settings.SoundsOn) return TimeSpan.Zero;
        try
        {
            var reader = new AudioFileReader(path) { Volume = _settings.EffectsVolume / 100f };
            var output = new WaveOutEvent();
            output.Init(Place(reader, name).ToWaveProvider());
            output.PlaybackStopped += (_, _) =>
            {
                try { output.Dispose(); reader.Dispose(); } catch (Exception) { /* already disposed */ }
            };
            output.Play();
            return reader.TotalTime;
        }
        catch (Exception)
        {
            return TimeSpan.Zero;
        }
    }

    /// <summary>Starts background music at the music volume. It plays under speech and doesn't delay it.</summary>
    public void PlayMusic(string name)
    {
        var path = Find(name);
        if (path == null || !_settings.MusicOn) return;
        try
        {
            StopMusic(fade: false);
            _musicReader = new AudioFileReader(path) { Volume = _settings.MusicVolume / 100f };
            _musicOutput = new WaveOutEvent();
            _musicOutput.Init(_musicReader);
            _musicOutput.Play();
        }
        catch (Exception) { /* silent is fine */ }
    }

    /// <summary>Stops the music, fading it out over about a second and a half if asked.</summary>
    public void StopMusic(bool fade = true)
    {
        var token = ++_musicToken;
        var reader = _musicReader;
        var output = _musicOutput;
        _musicReader = null;
        _musicOutput = null;
        if (output == null || reader == null) return;

        if (!fade)
        {
            output.Dispose();
            reader.Dispose();
            return;
        }
        FadeAndDispose(output, reader);
    }

    /// <summary>Starts a looping background sound (like the creek) at the background volume. Does nothing if it is already playing.</summary>
    public void PlayAmbient(string name)
    {
        if (_ambName == name && _ambOutput != null) return;
        var path = Find(name);
        if (path == null || !_settings.AmbienceOn) return;
        try
        {
            StopAmbient(fade: true);
            _ambReader = new AudioFileReader(path) { Volume = MainVolume };
            _ambOutput = new WaveOutEvent();
            _ambOutput.Init(Place(new LoopStream(_ambReader).ToSampleProvider(), name).ToWaveProvider());
            _ambOutput.Play();
            _ambName = name;
        }
        catch (Exception) { /* silent is fine */ }
    }

    /// <summary>Stops the background sound, fading it out over about a second and a half if asked.</summary>
    public void StopAmbient(bool fade = true)
    {
        StopAmbientLayer(fade); // the layer belongs to the main loop and never outlives it
        StopCreek(fade);
        StopWeather(fade);
        _ambToken++;
        var reader = _ambReader;
        var output = _ambOutput;
        _ambReader = null;
        _ambOutput = null;
        _ambName = null;
        if (output == null || reader == null) return;
        if (!fade) { output.Dispose(); reader.Dispose(); return; }
        FadeAndDispose(output, reader);
    }

    /// <summary>The background the game last asked for, kept even while background sounds are off, so it can come back.</summary>
    public (string Main, string? Layer)? Background { get; private set; }

    // How loud each loop is for where she stands: walking away from a place turns it down.
    private float _mainScale = 1f;
    private float _layerScale = 0.7f;

    /// <summary>
    /// Sets where she is by ear: a main loop and, if given, a second loop under it (the store's fire under its clock).
    /// A place whose sound is missing falls back to the creek, which is never far away.
    /// </summary>
    public void PlayBackground(string main, string? layer = null)
    {
        _creekScale = 0f;
        // The layer sits a little under the main loop so the two blend rather than compete.
        SetBackground(main, layer, 1f, 0.7f);
    }

    /// <summary>
    /// Out on the street: the town, with the nearest place you can hear over it. Nearness is 1 at the place and
    /// falls to 0 as she walks away, so its sound fades while the town comes back up.
    /// </summary>
    public void PlayNear(string? place, float nearness, float creek = 0f)
    {
        _creekScale = Math.Clamp(creek, 0f, 1f);
        float town = 1f - 0.8f * Math.Max(_creekScale, place == null ? 0f : nearness);
        if (place == null || nearness <= 0f || !Exists(place)) SetBackground("town", null, town, 0.7f);
        else SetBackground("town", place, town, nearness);
    }

    /// <summary>Starts or stops the street's creek loop to match how near the creek she is.</summary>
    private void UpdateCreek()
    {
        if (_creekScale <= 0f || !_settings.AmbienceOn || _ambName == "creek") { StopCreek(fade: true); return; }
        if (_creekOutput != null) return;
        var path = Find("creek");
        if (path == null) return;
        try
        {
            _creekReader = new AudioFileReader(path) { Volume = CreekVolume };
            _creekOutput = new WaveOutEvent();
            _creekOutput.Init(new LoopStream(_creekReader));
            _creekOutput.Play();
        }
        catch (Exception) { /* silent is fine */ }
    }

    private float CreekVolume => _settings.AmbienceVolume / 100f * _creekScale;

    private void StopCreek(bool fade)
    {
        var reader = _creekReader;
        var output = _creekOutput;
        _creekReader = null;
        _creekOutput = null;
        if (output == null || reader == null) return;
        if (!fade) { output.Dispose(); reader.Dispose(); return; }
        FadeAndDispose(output, reader);
    }

    private void SetBackground(string main, string? layer, float mainScale, float layerScale)
    {
        Background = (main, layer);
        _mainScale = mainScale;
        _layerScale = layerScale;
        bool have = Exists(main);
        PlayAmbient(have ? main : "creek");
        if (have && layer != null) PlayAmbientLayer(layer);
        else StopAmbientLayer(fade: true);
        UpdateCreek();
        UpdateWeather();
        ApplyVolumes();
    }

    public (float Main, float Layer) Scales => (_mainScale, _layerScale);

    public void Restore((string Main, string? Layer) background, (float Main, float Layer) scales) =>
        SetBackground(background.Main, background.Layer, scales.Main, scales.Layer);

    /// <summary>Plays the last background again, after it was turned back on or the player returns from learn game sounds.</summary>
    public void RestoreBackground()
    {
        if (Background is { } b) SetBackground(b.Main, b.Layer, _mainScale, _layerScale);
    }

    /// <summary>Starts a second looping background sound that plays along with the first, at the background volume.</summary>
    public void PlayAmbientLayer(string name)
    {
        if (_layerName == name && _layerOutput != null) return;
        var path = Find(name);
        if (path == null || !_settings.AmbienceOn) return;
        try
        {
            StopAmbientLayer(fade: true);
            _layerReader = new AudioFileReader(path) { Volume = LayerVolume };
            _layerOutput = new WaveOutEvent();
            _layerOutput.Init(new LoopStream(_layerReader));
            _layerOutput.Play();
            _layerName = name;
        }
        catch (Exception) { /* silent is fine */ }
    }

    private float MainVolume => _settings.AmbienceVolume / 100f * _mainScale;
    private float LayerVolume => _settings.AmbienceVolume / 100f * _layerScale;

    public void StopAmbientLayer(bool fade = true)
    {
        var reader = _layerReader;
        var output = _layerOutput;
        _layerReader = null;
        _layerOutput = null;
        _layerName = null;
        if (output == null || reader == null) return;
        if (!fade) { output.Dispose(); reader.Dispose(); return; }
        FadeAndDispose(output, reader);
    }

    /// <summary>Plays the background sound for a few seconds so the player can judge its volume.</summary>
    public void PreviewAmbient(string name)
    {
        StopAmbient(fade: false);
        _mainScale = 1f;
        PlayAmbient(name);
        var token = _ambToken;
        Task.Delay(3000).ContinueWith(_ =>
        {
            if (token == _ambToken) StopAmbient();
        }, TaskScheduler.Default);
    }

    /// <summary>Pauses everything that is playing, so the player can step away.</summary>
    public void Pause()
    {
        foreach (var o in AllOutputs())
            if (o?.PlaybackState == PlaybackState.Playing) o.Pause();
    }

    public void Resume()
    {
        foreach (var o in AllOutputs())
            if (o?.PlaybackState == PlaybackState.Paused) o.Play();
    }

    private List<WaveOutEvent?> AllOutputs()
    {
        var all = new List<WaveOutEvent?> { _output, _musicOutput, _ambOutput, _layerOutput, _creekOutput, _weatherOutput };
        lock (_layers) all.AddRange(_layers.Select(l => (WaveOutEvent?)l.Output));
        return all;
    }

    private static void FadeAndDispose(WaveOutEvent output, AudioFileReader reader)
    {
        Task.Run(async () =>
        {
            try
            {
                var start = reader.Volume;
                for (var i = 1; i <= 15; i++)
                {
                    reader.Volume = start * (1 - i / 15f);
                    await Task.Delay(100);
                }
            }
            catch (Exception) { /* already disposed */ }
            finally
            {
                output.Dispose();
                reader.Dispose();
            }
        });
    }

    /// <summary>Applies the current volume settings to whatever is playing right now.</summary>
    // ---- Weather: its own loop, heard only out of doors.

    private static readonly string[] Outdoors = { "town", "creek", "woodlot", "rockface", "cabin" };
    private WaveOutEvent? _weatherOutput;
    private AudioFileReader? _weatherReader;
    private string? _weatherName, _weather;

    /// <summary>The sound of today's weather, or null. A missing recording is simply silent.</summary>
    public string? WeatherSound
    {
        get => _weather;
        set { _weather = value; UpdateWeather(); }
    }

    private void UpdateWeather()
    {
        var name = _weather != null && Background is { } b && Outdoors.Contains(b.Main) && _weather != b.Main && _settings.AmbienceOn
            ? _weather : null;
        if (name == _weatherName && (name == null || _weatherOutput != null)) return;
        StopWeather();
        if (name == null || Find(name) is not { } path) return;
        try
        {
            _weatherReader = new AudioFileReader(path) { Volume = _settings.AmbienceVolume / 100f * 0.6f };
            _weatherOutput = new WaveOutEvent();
            _weatherOutput.Init(new LoopStream(_weatherReader));
            _weatherOutput.Play();
            _weatherName = name;
        }
        catch (Exception) { /* silent is fine */ }
    }

    private void StopWeather(bool fade = true)
    {
        var reader = _weatherReader;
        var output = _weatherOutput;
        _weatherReader = null;
        _weatherOutput = null;
        _weatherName = null;
        if (output == null || reader == null) return;
        if (!fade) { output.Dispose(); reader.Dispose(); return; }
        FadeAndDispose(output, reader);
    }

    public void ApplyVolumes()
    {
        try
        {
            if (_reader != null) _reader.Volume = _settings.EffectsVolume / 100f;
            lock (_layers) foreach (var l in _layers) l.Reader.Volume = _settings.EffectsVolume / 100f;
            if (_musicReader != null) _musicReader.Volume = _settings.MusicVolume / 100f;
            if (_ambReader != null) _ambReader.Volume = MainVolume;
            if (_layerReader != null) _layerReader.Volume = LayerVolume;
            if (_creekReader != null) _creekReader.Volume = CreekVolume;
            if (_weatherReader != null) _weatherReader.Volume = _settings.AmbienceVolume / 100f * 0.6f;
        }
        catch (Exception) { /* sound ended while we changed it */ }
    }

    /// <summary>Plays the music for a few seconds so the player can judge the volume.</summary>
    public void PreviewMusic(string name)
    {
        PlayMusic(name);
        var token = _musicToken;
        Task.Delay(3000).ContinueWith(_ =>
        {
            if (token == _musicToken) StopMusic();
        }, TaskScheduler.Default);
    }

    public void Dispose()
    {
        Stop();
        StopMusic(fade: false);
        StopAmbient(fade: false);
        StopAmbientLayer(fade: false);
    }
}

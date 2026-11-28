using NAudio.Wave;

namespace GoldenSprings.Audio;

/// <summary>Wraps a sound so it starts over when it ends, for background sounds that loop.</summary>
public sealed class LoopStream : WaveStream
{
    private readonly WaveStream _source;

    public LoopStream(WaveStream source) => _source = source;

    public override WaveFormat WaveFormat => _source.WaveFormat;
    public override long Length => _source.Length;

    public override long Position
    {
        get => _source.Position;
        set => _source.Position = value;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        var total = 0;
        while (total < count)
        {
            var read = _source.Read(buffer, offset + total, count - total);
            if (read == 0)
            {
                if (_source.Position == 0) break; // an empty sound: don't spin forever
                _source.Position = 0;
                continue;
            }
            total += read;
        }
        return total;
    }
}

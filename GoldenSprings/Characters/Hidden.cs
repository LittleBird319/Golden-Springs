using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoldenSprings.Characters;

/// <summary>
/// A number that is never in memory as itself, so a cheat engine searching for "250" finds nothing. It is kept twice, in two
/// different disguises, under a key that changes with every write. If the two disagree, someone has poked one, and the
/// smaller value wins. A zeroed Hidden reads as 0.
/// </summary>
public struct Hidden
{
    private int _a, _b, _key;

    public int Value
    {
        readonly get
        {
            int first = _a ^ _key, second = unchecked(_b - _key);
            return first == second ? first : Math.Min(first, second);
        }
        set
        {
            _key = Random.Shared.Next(1, int.MaxValue);
            _a = value ^ _key;
            _b = unchecked(value + _key);
        }
    }
}

/// <summary>A fixed row of Hidden numbers that saves and loads as a plain list.</summary>
[JsonConverter(typeof(HiddenIntsConverter))]
public sealed class HiddenInts : IEnumerable<int>
{
    private readonly Hidden[] _items;

    public HiddenInts(int count) => _items = new Hidden[count];

    public int Length => _items.Length;

    public int this[int index]
    {
        get => _items[index].Value;
        set => _items[index].Value = value;
    }

    public IEnumerator<int> GetEnumerator()
    {
        for (int i = 0; i < _items.Length; i++) yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class HiddenIntsConverter : JsonConverter<HiddenInts>
{
    public override HiddenInts Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        var values = JsonSerializer.Deserialize<int[]>(ref reader, options) ?? Array.Empty<int>();
        var result = new HiddenInts(Math.Max(Stats.Count, values.Length));
        for (int i = 0; i < values.Length; i++) result[i] = values[i];
        return result;
    }

    public override void Write(Utf8JsonWriter writer, HiddenInts value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value.ToArray(), options);
}

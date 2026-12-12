using System.Security.Cryptography;
using System.Text;

namespace GoldenSprings.Saving;

/// <summary>
/// Locks a save file so it can't be read or changed in a text editor. A changed file fails its check and is not loaded.
/// This stops ordinary players; someone who digs the key out of the program could still get past it.
/// </summary>
public static class SaveSeal
{
    private static readonly byte[] Mark = Encoding.ASCII.GetBytes("GSV1");
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes("Golden Springs save, 1848, Becky's poke"));
    private const int NonceSize = 12, TagSize = 16;

    public static byte[] Seal(string text)
    {
        var plain = Encoding.UTF8.GetBytes(text);
        var file = new byte[Mark.Length + NonceSize + TagSize + plain.Length];
        Mark.CopyTo(file, 0);
        var nonce = file.AsSpan(Mark.Length, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(Key, TagSize);
        aes.Encrypt(nonce, plain, file.AsSpan(Mark.Length + NonceSize + TagSize), file.AsSpan(Mark.Length + NonceSize, TagSize), Mark);
        return file;
    }

    /// <summary>The saved text. Throws if the file has been changed or damaged.</summary>
    public static string Open(byte[] file)
    {
        int start = Mark.Length + NonceSize + TagSize;
        if (file.Length < start || !file.AsSpan(0, Mark.Length).SequenceEqual(Mark))
            throw new InvalidDataException("Not a Golden Springs save.");
        var plain = new byte[file.Length - start];
        using var aes = new AesGcm(Key, TagSize);
        aes.Decrypt(file.AsSpan(Mark.Length, NonceSize), file.AsSpan(start), file.AsSpan(Mark.Length + NonceSize, TagSize), plain, Mark);
        return Encoding.UTF8.GetString(plain);
    }
}

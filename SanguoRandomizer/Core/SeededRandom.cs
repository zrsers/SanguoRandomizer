using System.Text;

namespace SanguoRandomizer.Core;

/// <summary>
/// Stateless, platform-independent seeded randomness.
/// The same seed text + category + id always gives the same number on every machine,
/// so a seed code can be shared and both zhoTW / zhoCN builds get the same mapping.
/// </summary>
public static class SeededRandom
{
    public static ulong SeedFromText(string seedText)
    {
        // FNV-1a 64-bit over the UTF-8 bytes of the trimmed seed.
        ulong hash = 14695981039346656037UL;
        foreach (byte b in Encoding.UTF8.GetBytes(seedText.Trim()))
        {
            hash ^= b;
            hash *= 1099511628211UL;
        }
        return hash;
    }

    private static ulong Mix(ulong z)
    {
        // SplitMix64 finalizer.
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    private static ulong HashText(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (byte b in Encoding.UTF8.GetBytes(text))
        {
            hash ^= b;
            hash *= 1099511628211UL;
        }
        return hash;
    }

    /// <summary>Pick an index in [0, count) for one text entry.</summary>
    public static int Pick(ulong seed, string category, int entryId, int count)
    {
        ulong h = Mix(seed ^ Mix(HashText(category)) ^ Mix((ulong)(uint)entryId));
        return (int)(h % (ulong)count);
    }

    private const string SeedAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Make a new, human-shareable seed code like "K7QX2M9D".</summary>
    public static string NewSeedCode(int length = 8)
    {
        var sb = new StringBuilder(length);
        for (int i = 0; i < length; i++)
            sb.Append(SeedAlphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(SeedAlphabet.Length)]);
        return sb.ToString();
    }
}

namespace HollowArmistice.Simulation.Core;

/// <summary>SplitMix64 generator. Its whole state is one number, so it is saved with the game.</summary>
public sealed class Rng
{
    public ulong State;
    public Rng() { }
    public Rng(ulong seed) => State = seed;

    public ulong NextU64()
    {
        ulong z = State += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
    /// <summary>Uniform integer in [0, max).</summary>
    public int Next(int max) => max <= 1 ? 0 : (int)(NextU64() % (ulong)max);
    public int Range(int lo, int hiInclusive) => lo + Next(hiInclusive - lo + 1);
    public Fix Unit() => new((long)(NextU64() % (ulong)Fix.Scale));
    public bool Chance(Fix p) => Unit() < p;
}

/// <summary>Separate streams, so that e.g. an extra weather roll never changes a battle.</summary>
public sealed class RngSet
{
    public Rng Weather = new(), Politics = new(), Ai = new(), Combat = new(), Misc = new();
    public RngSet() { }
    public RngSet(ulong seed)
    {
        var s = new Rng(seed);
        Weather = new(s.NextU64()); Politics = new(s.NextU64()); Ai = new(s.NextU64());
        Combat = new(s.NextU64()); Misc = new(s.NextU64());
    }
}

public static class StableHash
{
    /// <summary>FNV-1a; unlike string.GetHashCode it is the same in every process.</summary>
    public static uint Of(string s)
    {
        uint h = 2166136261;
        foreach (char c in s) { h ^= c; h *= 16777619; }
        return h;
    }
}

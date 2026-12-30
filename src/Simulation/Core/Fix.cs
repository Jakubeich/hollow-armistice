using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HollowArmistice.Simulation.Core;

/// <summary>
/// Deterministic fixed point number with six decimal places. All simulation maths uses this type
/// so that results do not depend on CPU, compiler or frame rate. Every operation truncates toward zero.
/// </summary>
[JsonConverter(typeof(FixJsonConverter))]
public readonly struct Fix(long raw) : IComparable<Fix>, IEquatable<Fix>
{
    public const long Scale = 1_000_000;
    public readonly long Raw = raw;

    public static readonly Fix Zero = new(0);
    public static readonly Fix One = new(Scale);
    public static readonly Fix Half = new(Scale / 2);

    public static Fix Ratio(long a, long b) => b == 0 ? Zero : new((long)((Int128)a * Scale / b));
    public static Fix Permille(long v) => new(v * (Scale / 1000));
    public static Fix Pct(long v) => new(v * (Scale / 100));
    /// <summary>Only for loading authored content, never for live simulation maths.</summary>
    public static Fix FromDecimal(decimal d) => new((long)Math.Round(d * Scale, MidpointRounding.AwayFromZero));

    public static implicit operator Fix(int v) => new(v * Scale);
    public static implicit operator Fix(long v) => new(v * Scale);

    public static Fix operator +(Fix a, Fix b) => new(a.Raw + b.Raw);
    public static Fix operator -(Fix a, Fix b) => new(a.Raw - b.Raw);
    public static Fix operator -(Fix a) => new(-a.Raw);
    public static Fix operator *(Fix a, Fix b)
    {
        long hi = Math.BigMul(a.Raw, b.Raw, out long lo);
        if ((hi == 0 && lo >= 0) || (hi == -1 && lo < 0)) return new(lo / Scale);
        return new((long)((Int128)a.Raw * b.Raw / Scale));
    }
    public static Fix operator /(Fix a, Fix b)
    {
        if (b.Raw == 0) return Zero;
        if (a.Raw is < 9_000_000_000_000 and > -9_000_000_000_000) return new(a.Raw * Scale / b.Raw);
        return new((long)((Int128)a.Raw * Scale / b.Raw));
    }
    public static bool operator <(Fix a, Fix b) => a.Raw < b.Raw;
    public static bool operator >(Fix a, Fix b) => a.Raw > b.Raw;
    public static bool operator <=(Fix a, Fix b) => a.Raw <= b.Raw;
    public static bool operator >=(Fix a, Fix b) => a.Raw >= b.Raw;
    public static bool operator ==(Fix a, Fix b) => a.Raw == b.Raw;
    public static bool operator !=(Fix a, Fix b) => a.Raw != b.Raw;

    public static Fix Min(Fix a, Fix b) => a.Raw < b.Raw ? a : b;
    public static Fix Max(Fix a, Fix b) => a.Raw > b.Raw ? a : b;
    public static Fix Clamp(Fix v, Fix lo, Fix hi) => Min(Max(v, lo), hi);
    public Fix Clamp01() => Clamp(this, Zero, One);
    public Fix Clamp100() => Clamp(this, Zero, 100);
    public static Fix Abs(Fix a) => a.Raw < 0 ? -a : a;
    public static Fix Lerp(Fix a, Fix b, Fix t) => a + (b - a) * t;

    /// <summary>Integer square root based, deterministic.</summary>
    public static Fix Sqrt(Fix v)
    {
        if (v.Raw <= 0) return Zero;
        Int128 n = (Int128)v.Raw * Scale;
        Int128 x = (Int128)Math.Sqrt((double)n);
        while (x * x > n) x--;
        while ((x + 1) * (x + 1) <= n) x++;
        return new((long)x);
    }

    public long Floor() => Raw >= 0 ? Raw / Scale : -((-Raw + Scale - 1) / Scale);
    public long Trunc() => Raw / Scale;
    public long Round() => Raw >= 0 ? (Raw + Scale / 2) / Scale : -((-Raw + Scale / 2) / Scale);
    /// <summary>Display and rendering only.</summary>
    public double ToDouble() => Raw / (double)Scale;
    public float F => (float)(Raw / (double)Scale);

    public int CompareTo(Fix o) => Raw.CompareTo(o.Raw);
    public bool Equals(Fix o) => Raw == o.Raw;
    public override bool Equals(object? o) => o is Fix f && f.Raw == Raw;
    public override int GetHashCode() => Raw.GetHashCode();
    public override string ToString() => ToDouble().ToString("0.######", CultureInfo.InvariantCulture);
    public string ToString(string f) => ToDouble().ToString(f, CultureInfo.InvariantCulture);
}

public sealed class FixJsonConverter : JsonConverter<Fix>
{
    public override Fix Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => new(r.GetInt64());
    public override void Write(Utf8JsonWriter w, Fix v, JsonSerializerOptions o) => w.WriteNumberValue(v.Raw);
}

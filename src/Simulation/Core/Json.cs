using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HollowArmistice.Simulation.Core;

public static class Json
{
    /// <summary>Simulation state: public fields, stable declaration order.</summary>
    public static readonly JsonSerializerOptions State = new()
    {
        IncludeFields = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        MaxDepth = 128,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    /// <summary>Authored content: snake_case, comments allowed, unknown fields are an error.</summary>
    public static readonly JsonSerializerOptions Content = new()
    {
        IncludeFields = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    /// <summary>World rules and starts: snake_case fields, enum values and dictionary keys as written in code.</summary>
    public static readonly JsonSerializerOptions World = new(Content) { Converters = { new JsonStringEnumConverter() } };
    static Json() { World.Converters.Clear(); World.Converters.Add(new JsonStringEnumConverter()); }
    /// <summary>Geometry files keep the exact field names of the map builder.</summary>
    public static readonly JsonSerializerOptions Plain = new() { IncludeFields = true };
    public static byte[] Bytes<T>(T v) => JsonSerializer.SerializeToUtf8Bytes(v, State);
    public static T Clone<T>(T v) => JsonSerializer.Deserialize<T>(Bytes(v), State)!;
    public static string Hash<T>(T v) => Convert.ToHexString(SHA256.HashData(Bytes(v)))[..16];
}

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFID.Sim.Core;

namespace DFID.Sim.Cli;

internal static class Files
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    public static void Write<T>(string path, T value)
    {
        using var stream = File.Open(path, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, value, Options);
    }

    public static T Read<T>(string path) =>
        Parse<T>(File.ReadAllBytes(path));
    public static T Parse<T>(byte[] bytes) =>
        JsonSerializer.Deserialize<T>(bytes, Options) ?? throw new JsonException("Null input.");
    public static string Json<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static string JsonDigest<T>(T value) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, Options)));

    private record Fixture(string Schema, bool Synthetic, string Frame, double SideLy, double CenterDistanceLy,
        double ReceptionYear, double ReferenceCoordinateYear)
    {
        [JsonExtensionData] public Dictionary<string, JsonElement>? Annotations { get; set; }
    }

    public static Cube Scenario(string path)
    {
        var f = Read<Fixture>(path);
        if (!f.Synthetic || f.Schema != "dfid-cube-example/0.2" || f.Frame != Cube.Frame)
            throw new ArgumentException("Unsupported scenario schema or frame.");
        return new(f.SideLy, f.CenterDistanceLy, f.ReceptionYear, f.ReferenceCoordinateYear);
    }
}

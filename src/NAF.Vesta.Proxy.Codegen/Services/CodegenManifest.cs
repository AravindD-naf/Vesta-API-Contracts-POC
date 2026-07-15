using System.Text.Json;
using System.Text.Json.Serialization;

namespace NAF.Vesta.Proxy.Codegen.Services;

internal sealed class CodegenManifest
{
    public const string FileName = ".codegen-manifest.json";

    public DateTimeOffset GeneratedAt { get; init; }

    public required string OpenApiUrl { get; init; }

    public string ApiVersion { get; init; } = string.Empty;

    public required string Scope { get; init; }

    public required IReadOnlyList<string> Files { get; init; }

    public static string GetManifestPath(string generatedRoot)
        => Path.Combine(generatedRoot, FileName);

    public static async Task<CodegenManifest?> ReadAsync(string generatedRoot, CancellationToken cancellationToken = default)
    {
        var path = GetManifestPath(generatedRoot);
        if (!File.Exists(path))
        {
            return null;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<CodegenManifest>(stream, SerializerOptions, cancellationToken);
    }

    public async Task WriteAsync(string generatedRoot, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(generatedRoot);
        var path = GetManifestPath(generatedRoot);
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, this, SerializerOptions, cancellationToken);
    }

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}

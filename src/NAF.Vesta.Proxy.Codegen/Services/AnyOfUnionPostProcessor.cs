using System.Text.RegularExpressions;

namespace NAF.Vesta.Proxy.Codegen.Services;

/// <summary>
/// NSwag models OpenAPI <c>anyOf</c> unions as empty shell types (e.g. <c>County2</c>).
/// Vesta returns the concrete enum member for <c>Address.county</c>, so map it to <c>County</c>.
/// </summary>
internal static partial class AnyOfUnionPostProcessor
{
    private static readonly HashSet<string> SkippedTypeNames = new(StringComparer.Ordinal)
    {
        "County2"
    };

    public static bool ShouldSkipType(string typeName) => SkippedTypeNames.Contains(typeName);

    public static string Process(string typeName, string sourceCode)
    {
        if (!string.Equals(typeName, "Address", StringComparison.Ordinal))
        {
            return sourceCode;
        }

        return AddressCountyPropertyRegex().Replace(
            sourceCode,
            """
            [System.Text.Json.Serialization.JsonPropertyName("county")]
            [System.Text.Json.Serialization.JsonConverter(typeof(CountyJsonConverter))]
            public County? County { get; set; } = default!;
            """);
    }

    [GeneratedRegex(
        @"\[System\.Text\.Json\.Serialization\.JsonPropertyName\(""county""\)\]\s*public County2\? County \{ get; set; \} = default!;",
        RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex AddressCountyPropertyRegex();
}

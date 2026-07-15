using NAF.Vesta.Proxy.Codegen.Options;

namespace NAF.Vesta.Proxy.Codegen.Services;

/// <summary>
/// Resolves whether generated model properties should be hidden from GraphQL input or output
/// based on OpenAPI <c>readOnly</c>/<c>writeOnly</c> markers and appsettings overrides.
/// </summary>
internal sealed class GraphQLFieldPolicy
{
    private readonly OpenApiGraphQLFieldIndex _index;
    private readonly HashSet<OpenApiGraphQLFieldIndex.FieldKey> _inputForceInclude;
    private readonly HashSet<OpenApiGraphQLFieldIndex.FieldKey> _inputForceIgnore;
    private readonly HashSet<OpenApiGraphQLFieldIndex.FieldKey> _outputForceInclude;
    private readonly HashSet<OpenApiGraphQLFieldIndex.FieldKey> _outputForceIgnore;

    private GraphQLFieldPolicy(
        OpenApiGraphQLFieldIndex index,
        HashSet<OpenApiGraphQLFieldIndex.FieldKey> inputForceInclude,
        HashSet<OpenApiGraphQLFieldIndex.FieldKey> inputForceIgnore,
        HashSet<OpenApiGraphQLFieldIndex.FieldKey> outputForceInclude,
        HashSet<OpenApiGraphQLFieldIndex.FieldKey> outputForceIgnore)
    {
        _index = index;
        _inputForceInclude = inputForceInclude;
        _inputForceIgnore = inputForceIgnore;
        _outputForceInclude = outputForceInclude;
        _outputForceIgnore = outputForceIgnore;
    }

    public static GraphQLFieldPolicy Empty { get; } = new(
        OpenApiGraphQLFieldIndex.Empty,
        [],
        [],
        [],
        []);

    public static GraphQLFieldPolicy Create(
        OpenApiGraphQLFieldIndex index,
        GraphQLCodegenOptions options,
        IReadOnlySet<string> knownSchemaNames,
        Action<string>? warn = null)
    {
        var inputForceInclude = ParseOverrides(
            options.InputReadOnly.ForceInclude,
            knownSchemaNames,
            "InputReadOnly.ForceInclude",
            warn);
        var inputForceIgnore = ParseOverrides(
            options.InputReadOnly.ForceIgnore,
            knownSchemaNames,
            "InputReadOnly.ForceIgnore",
            warn);
        var outputForceInclude = ParseOverrides(
            options.OutputWriteOnly.ForceInclude,
            knownSchemaNames,
            "OutputWriteOnly.ForceInclude",
            warn);
        var outputForceIgnore = ParseOverrides(
            options.OutputWriteOnly.ForceIgnore,
            knownSchemaNames,
            "OutputWriteOnly.ForceIgnore",
            warn);

        return new GraphQLFieldPolicy(
            index,
            inputForceInclude,
            inputForceIgnore,
            outputForceInclude,
            outputForceIgnore);
    }

    public bool ShouldIgnoreInput(string schemaName, string jsonPropertyName)
    {
        var key = new OpenApiGraphQLFieldIndex.FieldKey(schemaName, jsonPropertyName);

        if (_inputForceInclude.Contains(key))
        {
            return false;
        }

        if (_inputForceIgnore.Contains(key))
        {
            return true;
        }

        return _index.TryGetFlags(schemaName, jsonPropertyName, out var flags) && flags.ReadOnly;
    }

    public bool ShouldIgnoreOutput(string schemaName, string jsonPropertyName)
    {
        var key = new OpenApiGraphQLFieldIndex.FieldKey(schemaName, jsonPropertyName);

        if (_outputForceInclude.Contains(key))
        {
            return false;
        }

        if (_outputForceIgnore.Contains(key))
        {
            return true;
        }

        return _index.TryGetFlags(schemaName, jsonPropertyName, out var flags) && flags.WriteOnly;
    }

    private static HashSet<OpenApiGraphQLFieldIndex.FieldKey> ParseOverrides(
        IEnumerable<string> tokens,
        IReadOnlySet<string> knownSchemaNames,
        string settingName,
        Action<string>? warn)
    {
        var result = new HashSet<OpenApiGraphQLFieldIndex.FieldKey>();

        foreach (var token in tokens)
        {
            if (!TryParseFieldToken(token, out var schemaName, out var jsonPropertyName))
            {
                warn?.Invoke($"GraphQL override '{token}' in {settingName} is invalid; expected SchemaName.jsonPropertyName.");
                continue;
            }

            if (!knownSchemaNames.Contains(schemaName))
            {
                warn?.Invoke($"GraphQL override '{token}' in {settingName} references unknown schema '{schemaName}'.");
            }

            result.Add(new OpenApiGraphQLFieldIndex.FieldKey(schemaName, jsonPropertyName));
        }

        return result;
    }

    internal static bool TryParseFieldToken(string token, out string schemaName, out string jsonPropertyName)
    {
        schemaName = string.Empty;
        jsonPropertyName = string.Empty;

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var separatorIndex = token.IndexOf('.');
        if (separatorIndex <= 0 || separatorIndex >= token.Length - 1)
        {
            return false;
        }

        schemaName = token[..separatorIndex].Trim();
        jsonPropertyName = NormalizeJsonPropertyName(token[(separatorIndex + 1)..].Trim());
        return schemaName.Length > 0 && jsonPropertyName.Length > 0;
    }

    private static string NormalizeJsonPropertyName(string propertyToken)
    {
        if (string.IsNullOrEmpty(propertyToken)
            || propertyToken[0] == '$'
            || char.IsLower(propertyToken[0]))
        {
            return propertyToken;
        }

        return char.ToLowerInvariant(propertyToken[0]) + propertyToken[1..];
    }
}

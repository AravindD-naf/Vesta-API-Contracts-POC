using NJsonSchema;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Services;

internal sealed class OpenApiGraphQLFieldIndex
{
    private readonly Dictionary<FieldKey, FieldFlags> _fields;

    private OpenApiGraphQLFieldIndex(Dictionary<FieldKey, FieldFlags> fields)
    {
        _fields = fields;
    }

    public static OpenApiGraphQLFieldIndex Empty { get; } = new(new Dictionary<FieldKey, FieldFlags>());

    public static OpenApiGraphQLFieldIndex Build(OpenApiDocument document)
    {
        var fields = new Dictionary<FieldKey, FieldFlags>();

        foreach (var (schemaName, schema) in document.Components.Schemas)
        {
            foreach (var (jsonPropertyName, flags) in EnumerateProperties(schema))
            {
                fields[new FieldKey(schemaName, jsonPropertyName)] = flags;
            }
        }

        return new OpenApiGraphQLFieldIndex(fields);
    }

    public bool TryGetFlags(string schemaName, string jsonPropertyName, out FieldFlags flags)
        => _fields.TryGetValue(new FieldKey(schemaName, jsonPropertyName), out flags);

    public IReadOnlyCollection<string> SchemaNames
        => _fields.Keys.Select(k => k.SchemaName).Distinct(StringComparer.Ordinal).ToArray();

    private static IEnumerable<(string JsonPropertyName, FieldFlags Flags)> EnumerateProperties(JsonSchema schema)
    {
        foreach (var property in schema.Properties)
        {
            yield return (property.Key, new FieldFlags(property.Value.IsReadOnly, property.Value.IsWriteOnly));
        }

        foreach (var subSchema in schema.AllOf)
        {
            foreach (var property in EnumerateProperties(subSchema))
            {
                yield return property;
            }
        }
    }

    internal readonly record struct FieldKey(string SchemaName, string JsonPropertyName);

    internal readonly record struct FieldFlags(bool ReadOnly, bool WriteOnly);
}

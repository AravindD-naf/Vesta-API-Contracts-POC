using System.Text.RegularExpressions;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Services;

internal static partial class OpenApiScopeFilter
{
    private static readonly Dictionary<string, string> EntityAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Borrower business"] = "BorrowerBusiness",
        ["Closing adjustment"] = "ClosingAdjustment",
        ["Closing cost"] = "ClosingCost",
        ["Collateral exception"] = "CollateralException",
        ["Concurrent financing"] = "ConcurrentFinancing",
        ["Credit inquiry"] = "CreditInquiry",
        ["Non borrowing related party"] = "NonBorrowingRelatedParty",
        ["Pricing request"] = "PricingRequest",
        ["Property valuation"] = "PropertyValuation",
        ["Public record"] = "PublicRecord",
        ["Tax transcript request form"] = "TaxTranscriptRequestForm",
        ["Underwriting exception"] = "UnderwritingException"
    };

    public sealed record FilterResult(
        OpenApiDocument Document,
        int PathCount,
        int SchemaCount,
        IReadOnlyList<string> UnknownEntities);

    public static string GetScopeLabel(IReadOnlyList<string>? entities)
    {
        if (entities is null or { Count: 0 })
        {
            return "all";
        }

        return "entity:" + string.Join(",", entities);
    }

    public static FilterResult Apply(OpenApiDocument source, IReadOnlyList<string>? entities)
    {
        if (entities is null or { Count: 0 })
        {
            return new FilterResult(
                source,
                source.Paths.Count,
                source.Components.Schemas.Count,
                []);
        }

        var document = CloneDocument(source);
        var unknownEntities = new List<string>();
        var schemaNames = ResolveSeedSchemas(source, entities, unknownEntities);

        ExpandSchemaClosure(source, schemaNames);

        if (schemaNames.Count == 0)
        {
            document.Paths.Clear();
            document.Components.Schemas.Clear();

            return new FilterResult(document, 0, 0, unknownEntities);
        }

        var openApiJson = source.ToJson();
        var pathsSection = GetOpenApiPathsSectionJson(openApiJson);
        var pathSchemaRefs = IndexPathSchemaReferences(source.Paths.Keys, pathsSection);

        var pathsToRemove = document.Paths.Keys
            .Where(key => !PathMatchesScope(key, pathSchemaRefs, schemaNames, entities))
            .ToList();

        foreach (var key in pathsToRemove)
        {
            document.Paths.Remove(key);
        }

        EnrichSchemaClosureFromPaths(document, source, schemaNames);

        var schemasToRemove = document.Components.Schemas.Keys
            .Where(name => !schemaNames.Contains(name))
            .ToList();

        foreach (var schemaName in schemasToRemove)
        {
            document.Components.Schemas.Remove(schemaName);
        }

        return new FilterResult(
            document,
            document.Paths.Count,
            document.Components.Schemas.Count,
            unknownEntities);
    }

    private static void EnrichSchemaClosureFromPaths(
        OpenApiDocument document,
        OpenApiDocument source,
        HashSet<string> schemaNames)
    {
        var pathRefs = CollectPathOperationSchemaRefs(document, document.ToJson());
        var expanded = false;

        foreach (var refName in pathRefs)
        {
            if (schemaNames.Add(refName))
            {
                expanded = true;
            }
        }

        if (expanded)
        {
            ExpandSchemaClosure(source, schemaNames);
        }
    }

    private static HashSet<string> CollectPathOperationSchemaRefs(
        OpenApiDocument document,
        string openApiJson)
    {
        var pathsSection = GetOpenApiPathsSectionJson(openApiJson);
        var pathRefs = new HashSet<string>(StringComparer.Ordinal);

        foreach (var pathKey in document.Paths.Keys)
        {
            foreach (var refName in CollectSchemaNamesFromJson(ExtractPathJson(pathsSection, pathKey)))
            {
                pathRefs.Add(refName);
            }
        }

        return pathRefs;
    }

    private static string GetOpenApiPathsSectionJson(string openApiJson)
    {
        var pathsStart = openApiJson.IndexOf("\"paths\"", StringComparison.Ordinal);
        if (pathsStart < 0)
        {
            return openApiJson;
        }

        var objectStart = openApiJson.IndexOf('{', pathsStart);
        if (objectStart < 0)
        {
            return openApiJson;
        }

        return ExtractBalancedJsonObject(openApiJson, objectStart);
    }

    private static HashSet<string> ResolveSeedSchemas(
        OpenApiDocument source,
        IReadOnlyList<string> entities,
        List<string> unknownEntities)
    {
        var schemaNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var entity in entities)
        {
            if (string.IsNullOrWhiteSpace(entity))
            {
                continue;
            }

            var resolved = ResolveEntityName(entity.Trim());
            if (source.Components.Schemas.ContainsKey(resolved))
            {
                schemaNames.Add(resolved);
            }
            else
            {
                unknownEntities.Add(entity);
            }
        }

        return schemaNames;
    }

    private static string ResolveEntityName(string entity)
        => EntityAliases.TryGetValue(entity, out var alias) ? alias : entity;

    private static Dictionary<string, HashSet<string>> IndexPathSchemaReferences(
        IEnumerable<string> pathKeys,
        string openApiJson)
    {
        var index = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var pathKey in pathKeys)
        {
            index[pathKey] = CollectSchemaNamesFromJson(ExtractPathJson(openApiJson, pathKey));
        }

        return index;
    }

    private static string ExtractPathJson(string openApiJson, string pathKey)
    {
        var searchKey = "\"" + pathKey.Replace("\\", "\\\\", StringComparison.Ordinal) + "\"";
        var startIndex = openApiJson.IndexOf(searchKey, StringComparison.Ordinal);
        if (startIndex < 0)
        {
            return string.Empty;
        }

        var objectStart = openApiJson.IndexOf('{', startIndex + searchKey.Length);
        if (objectStart < 0)
        {
            return string.Empty;
        }

        return ExtractBalancedJsonObject(openApiJson, objectStart);
    }

    private static string ExtractBalancedJsonObject(string json, int startIndex)
    {
        var depth = 0;

        for (var i = startIndex; i < json.Length; i++)
        {
            if (json[i] == '{')
            {
                depth++;
            }
            else if (json[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return json[startIndex..(i + 1)];
                }
            }
        }

        return string.Empty;
    }

    private static bool PathMatchesScope(
        string pathKey,
        IReadOnlyDictionary<string, HashSet<string>> pathSchemaRefs,
        HashSet<string> schemaNames,
        IReadOnlyList<string> entities)
    {
        if (pathKey.StartsWith("/loans", StringComparison.OrdinalIgnoreCase)
            && entities.Any(entity =>
                string.Equals(ResolveEntityName(entity.Trim()), "Loan", StringComparison.Ordinal)))
        {
            return true;
        }

        if (!pathSchemaRefs.TryGetValue(pathKey, out var pathRefs))
        {
            return false;
        }

        foreach (var refName in pathRefs)
        {
            if (schemaNames.Contains(refName))
            {
                return true;
            }
        }

        return false;
    }

    private static OpenApiDocument CloneDocument(OpenApiDocument source)
    {
        return OpenApiDocument.FromJsonAsync(source.ToJson()).GetAwaiter().GetResult();
    }

    private static HashSet<string> CollectSchemaNamesFromJson(string json)
    {
        var schemaNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in SchemaReferenceRegex().Matches(json))
        {
            schemaNames.Add(match.Groups["name"].Value);
        }

        return schemaNames;
    }

    private static void ExpandSchemaClosure(OpenApiDocument source, HashSet<string> schemaNames)
    {
        var openApiJson = source.ToJson();
        var componentsSection = GetOpenApiComponentsSectionJson(openApiJson);
        var queue = new Queue<string>(schemaNames);

        while (queue.Count > 0)
        {
            var name = queue.Dequeue();
            var schemaJson = ExtractComponentSchemaJson(componentsSection, name);
            if (string.IsNullOrEmpty(schemaJson))
            {
                continue;
            }

            foreach (var refName in CollectSchemaNamesFromJson(schemaJson))
            {
                if (schemaNames.Add(refName))
                {
                    queue.Enqueue(refName);
                }
            }
        }
    }

    private static string GetOpenApiComponentsSectionJson(string openApiJson)
    {
        var componentsStart = openApiJson.IndexOf("\"components\"", StringComparison.Ordinal);
        if (componentsStart < 0)
        {
            return string.Empty;
        }

        var schemasStart = openApiJson.IndexOf("\"schemas\"", componentsStart, StringComparison.Ordinal);
        if (schemasStart < 0)
        {
            return string.Empty;
        }

        var objectStart = openApiJson.IndexOf('{', schemasStart);
        if (objectStart < 0)
        {
            return string.Empty;
        }

        return ExtractBalancedJsonObject(openApiJson, objectStart);
    }

    private static string ExtractComponentSchemaJson(string componentsSection, string schemaName)
    {
        var searchKey = "\"" + schemaName + "\"";
        var startIndex = componentsSection.IndexOf(searchKey, StringComparison.Ordinal);
        if (startIndex < 0)
        {
            return string.Empty;
        }

        var objectStart = componentsSection.IndexOf('{', startIndex + searchKey.Length);
        if (objectStart < 0)
        {
            return string.Empty;
        }

        return ExtractBalancedJsonObject(componentsSection, objectStart);
    }

    [GeneratedRegex("#/components/schemas/(?<name>[A-Za-z0-9_\\-.]+)", RegexOptions.Compiled)]
    private static partial Regex SchemaReferenceRegex();
}

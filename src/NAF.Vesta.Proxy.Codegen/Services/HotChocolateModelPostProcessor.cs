using System.Text;
using System.Text.RegularExpressions;

namespace NAF.Vesta.Proxy.Codegen.Services;

internal static partial class HotChocolateModelPostProcessor
{
    private static readonly string[] UnbindableTypePatterns =
    [
        @"\bJsonElement\b",
        @"\bbyte\[\]",
        @"\bStream\b",
        @"\bJToken\b",
        @"\bJObject\b"
    ];

    private const string ObjectBagAnyTypeAttribute =
        "[global::HotChocolate.GraphQLType(typeof(global::HotChocolate.Types.AnyType))]";

    private const string IgnoreInputAttribute =
        "[global::NAF.Vesta.Proxy.Generated.GraphQL.GraphQLIgnoreInput]";

    private const string IgnoreOutputAttribute =
        "[global::NAF.Vesta.Proxy.Generated.GraphQL.GraphQLIgnoreOutput]";

    public sealed record PostProcessResult(
        string Code,
        int IgnoreCount,
        int AnyTypeCount,
        int IgnoreInputCount,
        int IgnoreOutputCount);

    public static PostProcessResult Process(
        string typeName,
        string sourceCode,
        GraphQLFieldPolicy policy)
    {
        var ignoreCount = 0;
        var anyTypeCount = 0;
        var ignoreInputCount = 0;
        var ignoreOutputCount = 0;
        var propertyCount = 0;
        var inputVisiblePropertyCount = 0;
        var lines = sourceCode.Split('\n');
        var output = new StringBuilder(sourceCode.Length + 512);
        var needsHotChocolateUsing = false;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.TrimStart();

            if (trimmed.StartsWith("public ", StringComparison.Ordinal)
                && trimmed.Contains('{')
                && !trimmed.Contains('('))
            {
                var indent = line[..^trimmed.Length];
                var jsonPropertyName = ResolveJsonPropertyName(lines, i, trimmed);
                var annotationsAdded = false;
                propertyCount++;

                if (IsObjectValuedStringDictionaryProperty(trimmed))
                {
                    output.Append(indent).AppendLine(ObjectBagAnyTypeAttribute);
                    needsHotChocolateUsing = true;
                    anyTypeCount++;
                    annotationsAdded = true;

                    if (policy.ShouldIgnoreInput(typeName, jsonPropertyName))
                    {
                        output.Append(indent).AppendLine(IgnoreInputAttribute);
                        ignoreInputCount++;
                    }
                    else
                    {
                        inputVisiblePropertyCount++;
                    }

                    if (policy.ShouldIgnoreOutput(typeName, jsonPropertyName))
                    {
                        output.Append(indent).AppendLine(IgnoreOutputAttribute);
                        ignoreOutputCount++;
                    }
                }
                else if (ShouldFullyIgnoreProperty(trimmed))
                {
                    output.Append(indent).AppendLine("[global::HotChocolate.GraphQLIgnore]");
                    needsHotChocolateUsing = true;
                    ignoreCount++;
                    annotationsAdded = true;
                }
                else
                {
                    if (policy.ShouldIgnoreInput(typeName, jsonPropertyName))
                    {
                        output.Append(indent).AppendLine(IgnoreInputAttribute);
                        ignoreInputCount++;
                        annotationsAdded = true;
                    }
                    else
                    {
                        inputVisiblePropertyCount++;
                    }

                    if (policy.ShouldIgnoreOutput(typeName, jsonPropertyName))
                    {
                        output.Append(indent).AppendLine(IgnoreOutputAttribute);
                        ignoreOutputCount++;
                        annotationsAdded = true;
                    }
                }

                if (annotationsAdded && !needsHotChocolateUsing)
                {
                    needsHotChocolateUsing = true;
                }
            }

            output.AppendLine(line.TrimEnd('\r'));
        }

        if (ignoreCount == 0
            && anyTypeCount == 0
            && ignoreInputCount == 0
            && ignoreOutputCount == 0)
        {
            return new PostProcessResult(sourceCode, 0, 0, 0, 0);
        }

        var result = output.ToString();

        if (propertyCount > 0 && inputVisiblePropertyCount == 0)
        {
            result = InsertSchemaPlaceholderProperty(result, typeName);
        }

        if (needsHotChocolateUsing && !result.Contains("HotChocolate", StringComparison.Ordinal))
        {
            var usingIndex = result.IndexOf("namespace ", StringComparison.Ordinal);
            if (usingIndex >= 0)
            {
                result = result.Insert(usingIndex, "using HotChocolate;\n\n");
            }
        }

        return new PostProcessResult(result, ignoreCount, anyTypeCount, ignoreInputCount, ignoreOutputCount);
    }

    private static string InsertSchemaPlaceholderProperty(string sourceCode, string typeName)
    {
        var classMarker = $"public partial class {typeName}";
        var classIndex = sourceCode.IndexOf(classMarker, StringComparison.Ordinal);
        if (classIndex < 0)
        {
            return sourceCode;
        }

        var openBraceIndex = sourceCode.IndexOf('{', classIndex);
        if (openBraceIndex < 0)
        {
            return sourceCode;
        }

        var closeBraceIndex = FindMatchingCloseBrace(sourceCode, openBraceIndex);
        if (closeBraceIndex < 0)
        {
            return sourceCode;
        }

        var lineStart = sourceCode.LastIndexOf('\n', closeBraceIndex - 1) + 1;
        var classBodyIndent = sourceCode[lineStart..closeBraceIndex];
        var propertyIndent = classBodyIndent + "    ";

        var property =
            "\n" +
            $"{propertyIndent}[System.Text.Json.Serialization.JsonIgnore]\n" +
            $"{propertyIndent}[global::NAF.Vesta.Proxy.Generated.GraphQL.GraphQLIgnoreOutput]\n" +
            $"{propertyIndent}public bool? SchemaPlaceholder {{ get; set; }} = default!;\n";

        return sourceCode.Insert(lineStart, property);
    }

    private static int FindMatchingCloseBrace(string code, int openIndex)
    {
        var depth = 0;
        for (var i = openIndex; i < code.Length; i++)
        {
            switch (code[i])
            {
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }

                    break;
            }
        }

        return -1;
    }

    private static string ResolveJsonPropertyName(string[] lines, int propertyLineIndex, string propertyLine)
    {
        for (var i = propertyLineIndex - 1; i >= 0; i--)
        {
            var trimmed = lines[i].Trim();

            if (trimmed.StartsWith("public ", StringComparison.Ordinal) && trimmed.Contains('{'))
            {
                break;
            }

            var jsonNameMatch = JsonPropertyNameRegex().Match(trimmed);
            if (jsonNameMatch.Success)
            {
                return jsonNameMatch.Groups[1].Value;
            }
        }

        var propertyName = PropertyNameRegex().Match(propertyLine);
        if (propertyName.Success)
        {
            return ToCamelCase(propertyName.Groups[1].Value);
        }

        return string.Empty;
    }

    private static string ToCamelCase(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        if (char.IsLower(value[0]))
        {
            return value;
        }

        return char.ToLowerInvariant(value[0]) + value[1..];
    }

    private static bool IsObjectValuedStringDictionaryProperty(string propertyLine)
    {
        if (!IsStringKeyedDictionary(propertyLine))
        {
            return false;
        }

        return ObjectValuedStringDictionaryRegex().IsMatch(propertyLine);
    }

    private static bool ShouldFullyIgnoreProperty(string propertyLine)
    {
        if (IsObjectValuedStringDictionaryProperty(propertyLine))
        {
            return false;
        }

        if (propertyLine.Contains("JsonExtensionData", StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var pattern in UnbindableTypePatterns)
        {
            if (Regex.IsMatch(propertyLine, pattern))
            {
                return true;
            }
        }

        if (Regex.IsMatch(propertyLine, @"\bobject\b"))
        {
            return true;
        }

        return false;
    }

    private static bool IsStringKeyedDictionary(string propertyLine)
    {
        return Regex.IsMatch(propertyLine, @"\bIDictionary<string,")
            || Regex.IsMatch(propertyLine, @"\bDictionary<string,")
            || Regex.IsMatch(propertyLine, @"\bIReadOnlyDictionary<string,");
    }

    [GeneratedRegex(@"\bJsonPropertyName\(""([^""]+)""\)")]
    private static partial Regex JsonPropertyNameRegex();

    [GeneratedRegex(@"public\s+[\w<>,\[\].?\s]+\s+(\w+)\s+\{")]
    private static partial Regex PropertyNameRegex();

    [GeneratedRegex(@"\b(?:IReadOnlyDictionary|IDictionary|Dictionary)<string,\s*object\??>")]
    private static partial Regex ObjectValuedStringDictionaryRegex();
}

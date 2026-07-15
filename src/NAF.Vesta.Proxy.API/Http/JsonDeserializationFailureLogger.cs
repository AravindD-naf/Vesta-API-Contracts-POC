using System.Text.Json;
using NAF.Vesta.Proxy.Generated.Clients;

namespace NAF.Vesta.Proxy.API.Http;

internal static class JsonDeserializationFailureLogger
{
    public static void Log(
        ILogger logger,
        ApiException apiException,
        string? operationContext = null)
    {
        var jsonException = FindJsonException(apiException);
        if (jsonException is null)
        {
            return;
        }

        var path = jsonException.Path ?? "(unknown)";
        var value = TryReadJsonValueAtPath(apiException.Response, path);

        if (operationContext is null)
        {
            logger.LogError(
                apiException,
                "Vesta API JSON deserialization failed. Status: {StatusCode}, Path: {JsonPath}, Value: {JsonValue}",
                apiException.StatusCode,
                path,
                value ?? "(unavailable)");
        }
        else
        {
            logger.LogError(
                apiException,
                "Vesta API JSON deserialization failed. Context: {Context}, Status: {StatusCode}, Path: {JsonPath}, Value: {JsonValue}",
                operationContext,
                apiException.StatusCode,
                path,
                value ?? "(unavailable)");
        }
    }

    internal static JsonException? FindJsonException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is JsonException jsonException)
            {
                return jsonException;
            }
        }

        return null;
    }

    internal static string? TryReadJsonValueAtPath(string? json, string path)
    {
        if (string.IsNullOrWhiteSpace(json)
            || string.IsNullOrWhiteSpace(path)
            || !path.StartsWith('$'))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (!TryNavigate(document.RootElement, path, out var element))
            {
                return null;
            }

            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Null => null,
                _ => element.GetRawText()
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryNavigate(JsonElement current, string path, out JsonElement element)
    {
        element = current;
        var index = 1; // skip leading '$'

        while (index < path.Length)
        {
            if (path[index] == '.')
            {
                index++;
                var start = index;
                while (index < path.Length && path[index] != '.' && path[index] != '[')
                {
                    index++;
                }

                var propertyName = path[start..index];
                if (!element.TryGetProperty(propertyName, out element))
                {
                    return false;
                }

                continue;
            }

            if (path[index] == '[')
            {
                index++;
                var start = index;
                while (index < path.Length && path[index] != ']')
                {
                    index++;
                }

                if (!int.TryParse(path[start..index], out var arrayIndex))
                {
                    return false;
                }

                index++; // skip ']'
                if (arrayIndex < 0 || arrayIndex >= element.GetArrayLength())
                {
                    return false;
                }

                element = element[arrayIndex];
                continue;
            }

            return false;
        }

        return true;
    }
}

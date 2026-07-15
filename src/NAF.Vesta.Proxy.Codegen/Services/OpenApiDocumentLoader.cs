using System.Net;
using System.Net.Http.Headers;
using NAF.Vesta.Proxy.Codegen.Options;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Services;

internal sealed class OpenApiDocumentLoader
{
    public async Task<(OpenApiDocument Document, int? StatusCode)> LoadAsync(
        VestaCodegenOptions options,
        CancellationToken cancellationToken = default)
    {
        var openApiUrl = options.OpenApiUrl;
        if (string.IsNullOrWhiteSpace(openApiUrl))
        {
            throw new InvalidOperationException("Vesta:OpenApiUrl is required.");
        }

        if (IsLocalPath(openApiUrl))
        {
            var path = ResolveLocalPath(openApiUrl);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"OpenAPI file not found: {path}");
            }

            await using var stream = File.OpenRead(path);
            var fileJson = await new StreamReader(stream).ReadToEndAsync(cancellationToken);
            var document = await OpenApiDocument.FromJsonAsync(fileJson, cancellationToken: cancellationToken);
            return (document, null);
        }

        using var httpClient = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, openApiUrl);

        if (!string.IsNullOrWhiteSpace(options.ApiKey))
        {
            request.Headers.TryAddWithoutValidation("Authorization", $"Token {options.ApiKey}");
        }

        request.Headers.TryAddWithoutValidation("X-Api-Version", options.ApiVersion);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var statusCode = (int)response.StatusCode;

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new InvalidOperationException(
                $"OpenAPI fetch failed with {(int)response.StatusCode} {response.StatusCode}. Check Vesta:ApiKey.");
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException(
                $"OpenAPI fetch failed with 404 Not Found. Check Vesta:OpenApiUrl.");
        }

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var openApiDocument = await OpenApiDocument.FromJsonAsync(json, cancellationToken: cancellationToken);
        return (openApiDocument, statusCode);
    }

    private static bool IsLocalPath(string value)
    {
        if (value.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return Path.IsPathRooted(value)
            || value.StartsWith(".\\", StringComparison.Ordinal)
            || value.StartsWith("./", StringComparison.Ordinal)
            || value.StartsWith("..\\", StringComparison.Ordinal)
            || value.StartsWith("../", StringComparison.Ordinal);
    }

    private static string ResolveLocalPath(string value)
    {
        if (value.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(value).LocalPath;
        }

        if (!Path.IsPathRooted(value))
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, value));
        }

        return Path.GetFullPath(value);
    }
}

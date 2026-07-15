using NAF.Vesta.Proxy.Generated.Clients;

namespace NAF.Vesta.Proxy.API.Http;

/// <summary>
/// Logs JSON deserialization failures with <see cref="System.Text.Json.JsonException.Path"/> and the raw value at that path.
/// </summary>
public sealed class LoggingVestaApiClient : VestaApiClient
{
    private readonly ILogger<LoggingVestaApiClient> _logger;

    public LoggingVestaApiClient(HttpClient httpClient, ILogger<LoggingVestaApiClient> logger)
        : base(httpClient)
    {
        _logger = logger;
        ReadResponseAsString = true;
    }

    protected override async Task<ObjectResponseResult<T>> ReadObjectResponseAsync<T>(
        HttpResponseMessage response,
        IReadOnlyDictionary<string, IEnumerable<string>> headers,
        CancellationToken cancellationToken)
    {
        try
        {
            return await base.ReadObjectResponseAsync<T>(response, headers, cancellationToken);
        }
        catch (ApiException ex) when (JsonDeserializationFailureLogger.FindJsonException(ex) is not null)
        {
            JsonDeserializationFailureLogger.Log(_logger, ex);
            throw;
        }
    }
}

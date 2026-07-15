namespace NAF.Vesta.Proxy.API.Options;

public sealed class VestaClientOptions
{
    public const string SectionName = "Vesta";

    public string BaseUrl { get; set; } = "https://naf.beta.vesta.com/api/v1";

    public string ApiVersion { get; set; } = "26.3";

    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60;

    public int HandlerLifetimeMinutes { get; set; } = 5;
}

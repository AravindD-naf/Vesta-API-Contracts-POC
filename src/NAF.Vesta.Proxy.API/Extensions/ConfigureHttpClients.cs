using Microsoft.Extensions.Options;
using NAF.Vesta.Proxy.API.Http;
using NAF.Vesta.Proxy.API.Options;
using NAF.Vesta.Proxy.Generated.Clients;

namespace NAF.Vesta.Proxy.API.Extensions;

public static class ConfigureHttpClients
{
    public static IServiceCollection AddVestaApiClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var vestaSection = configuration.GetSection(VestaClientOptions.SectionName);
        services.Configure<VestaClientOptions>(vestaSection);
        var vestaOptions = vestaSection.Get<VestaClientOptions>() ?? new VestaClientOptions();

        services.AddTransient<VestaApiLoggingHandler>();
        services.AddHttpClient<IVestaApiClient, LoggingVestaApiClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<VestaClientOptions>>().Value;
                var baseUrl = options.BaseUrl ?? "https://naf.beta.vesta.com/api/v1";
                var apiKey = options.ApiKey ?? string.Empty;
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
                client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Token {apiKey}");
                client.DefaultRequestHeaders.TryAddWithoutValidation("X-Api-Version", options.ApiVersion ?? "26.2");
            })
            .AddHttpMessageHandler<VestaApiLoggingHandler>()
            .SetHandlerLifetime(TimeSpan.FromMinutes(vestaOptions.HandlerLifetimeMinutes));

        return services;
    }
}

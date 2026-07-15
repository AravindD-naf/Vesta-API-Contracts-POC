using System.Net;
using System.Text;

namespace NAF.Vesta.Proxy.API.Http;

public sealed class VestaApiLoggingHandler(ILogger<VestaApiLoggingHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        // Just wanted to log the rate limit headers when we hit Vesta API
        if (response.Headers.TryGetValues("RateLimit-Limit", out var rateLimitValues) &&
            response.Headers.TryGetValues("RateLimit-Remaining", out var rateLimitRemainingValues) &&
            response.Headers.TryGetValues("RateLimit-Reset", out var rateLimitResetValues))
        {
            var rateLimit = rateLimitValues.FirstOrDefault();
            var rateLimitRemaining = rateLimitRemainingValues.FirstOrDefault();
            var rateLimitReset = rateLimitResetValues.FirstOrDefault();

            logger.LogInformation(
                "Vesta API Rate Limit: {RateLimit}, Remaining: {RateLimitRemaining}, Reset: {RateLimitReset}",
                rateLimit,
                rateLimitRemaining,
                rateLimitReset);
        }

        if ((int)response.StatusCode < (int)HttpStatusCode.BadRequest)
        {
            return response;
        }

        var responseBody = response.Content is null
            ? string.Empty
            : await response.Content.ReadAsStringAsync(cancellationToken);

        var method = request.Method.Method;
        var uri = request.RequestUri?.PathAndQuery ?? "(unknown)";

        logger.LogWarning(
            "Vesta API {Method} {Uri} failed with {StatusCode}. Response body: {ResponseBody}",
            method,
            uri,
            (int)response.StatusCode,
            responseBody);

        if (response.Content is not null)
        {
            var mediaType = response.Content.Headers.ContentType?.MediaType ?? "application/json";
            response.Content = new StringContent(responseBody, Encoding.UTF8, mediaType);
        }

        return response;
    }
}

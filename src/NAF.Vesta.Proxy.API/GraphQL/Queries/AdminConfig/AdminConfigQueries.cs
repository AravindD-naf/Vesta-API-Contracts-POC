using NAF.Vesta.Proxy.Generated.Clients;
using NAF.Vesta.Proxy.Generated.Models;

namespace NAF.Vesta.Proxy.API.GraphQL.Queries.AdminConfig;

[QueryType]
public static partial class AdminConfigQueries
{
    public static Task<ProcessVersionsResponse> GetAdminConfig(
        IVestaApiClient client,
        CancellationToken cancellationToken)
        => client.GetProcessVersionsAsync(cancellationToken);
}
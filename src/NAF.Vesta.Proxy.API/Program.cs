using ChilliCream.Nitro.App;
using HotChocolate.Caching;
using HotChocolate.Types.Descriptors;
using NAF.Vesta.Proxy.API.Extensions;
using NAF.Vesta.Proxy.API.GraphQL;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddVestaApiClient(builder.Configuration);

ILoggerFactory? graphQlLoggerFactory = null;

// TODO: A lot of this is probably not needed; can probably tighten/configure this much better

builder.AddGraphQL("naf_vesta_proxy_api")
    .ModifyOptions(o => o.EnableSemanticIntrospection = false)
    .ModifyServerOptions(o =>
    {
        o.Tool.Enable = true;
        o.Tool.ServeMode = ServeMode.Embedded;
        o.EnableGetRequests = true;
    })
    .AddConvention<INamingConventions, VestaEnumNamingConventions>() // Preserves PascalCase enum values (e.g. BelknapCounty) vs HC default SCREAMING_SNAKE_CASE
    .AddJsonTypeConverter()
    .AddTypes()
    .UseQueryCache() // Adds result caching for subsequent queries to the GET endpoint
    .AddCacheControl()
    .ModifyCacheControlOptions(o =>
    {
        o.Enable = true;
        o.DefaultMaxAge = 60;
        o.DefaultScope = CacheControlScope.Public;
        o.ApplyDefaults = true;
    })
    .AddErrorFilter(error =>
    {
        if (error.Exception is { } exception)
        {
            graphQlLoggerFactory?
                .CreateLogger("GraphQL")
                .LogError(
                    exception,
                    "GraphQL execution failed at path {Path}",
                    error.Path?.ToString() ?? "(root)");
        }

        return error;
    })
    .ModifyRequestOptions(o =>
    {
        if (builder.Environment.IsDevelopment())
        {
            o.IncludeExceptionDetails = true;
        }
    });

var app = builder.Build();

graphQlLoggerFactory = app.Services.GetRequiredService<ILoggerFactory>();

app.MapGraphQL(schemaName: "naf_vesta_proxy_api");

app.RunWithGraphQLCommands(args);

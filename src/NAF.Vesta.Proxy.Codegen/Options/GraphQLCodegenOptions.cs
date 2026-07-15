namespace NAF.Vesta.Proxy.Codegen.Options;

/// <summary>
/// GraphQL field visibility overrides applied during model post-processing.
/// Tokens use <c>SchemaName.jsonPropertyName</c> (e.g. <c>Loan.computedFields</c>).
/// </summary>
public sealed class GraphQLCodegenOptions
{
    public GraphQLFieldOverrideList InputReadOnly { get; init; } = new();

    public GraphQLFieldOverrideList OutputWriteOnly { get; init; } = new();
}

public sealed class GraphQLFieldOverrideList
{
    public string[] ForceInclude { get; init; } = [];

    public string[] ForceIgnore { get; init; } = [];
}

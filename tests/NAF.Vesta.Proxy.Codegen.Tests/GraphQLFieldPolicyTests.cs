using NAF.Vesta.Proxy.Codegen.Options;
using NAF.Vesta.Proxy.Codegen.Services;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class GraphQLFieldPolicyTests
{
    [Fact]
    public void ShouldIgnoreInput_honors_read_only_from_openapi()
    {
        var policy = CreatePolicy(new GraphQLCodegenOptions());

        Assert.True(policy.ShouldIgnoreInput("Loan", "closingDate"));
        Assert.False(policy.ShouldIgnoreInput("Loan", "closingDateEstimate"));
    }

    [Fact]
    public void ShouldIgnoreOutput_honors_write_only_from_openapi()
    {
        var policy = CreatePolicy(new GraphQLCodegenOptions());

        Assert.True(policy.ShouldIgnoreOutput("CollectionItem", "$action"));
        Assert.False(policy.ShouldIgnoreOutput("CollectionItem", "id"));
    }

    [Fact]
    public void ForceInclude_overrides_read_only_for_input()
    {
        var policy = CreatePolicy(new GraphQLCodegenOptions
        {
            InputReadOnly = new GraphQLFieldOverrideList
            {
                ForceInclude = ["Loan.customFields"]
            }
        });

        Assert.True(policy.ShouldIgnoreInput("Loan", "computedFields"));
        Assert.False(policy.ShouldIgnoreInput("Loan", "customFields"));
    }

    [Fact]
    public void ForceIgnore_overrides_writable_for_input()
    {
        var policy = CreatePolicy(new GraphQLCodegenOptions
        {
            InputReadOnly = new GraphQLFieldOverrideList
            {
                ForceIgnore = ["Loan.closingDateEstimate"]
            }
        });

        Assert.True(policy.ShouldIgnoreInput("Loan", "closingDateEstimate"));
    }

    [Fact]
    public void TryParseFieldToken_normalizes_pascal_case_property_names()
    {
        Assert.True(GraphQLFieldPolicy.TryParseFieldToken(
            "Loan.ComputedFields",
            out var schemaName,
            out var jsonPropertyName));
        Assert.Equal("Loan", schemaName);
        Assert.Equal("computedFields", jsonPropertyName);
    }

    [Fact]
    public void Create_warns_for_unknown_schema_tokens()
    {
        var warnings = new List<string>();
        var document = LoadFixture("openapi-readonly.json");
        var index = OpenApiGraphQLFieldIndex.Build(document);
        var knownSchemaNames = new HashSet<string>(document.Components.Schemas.Keys, StringComparer.Ordinal);

        GraphQLFieldPolicy.Create(
            index,
            new GraphQLCodegenOptions
            {
                InputReadOnly = new GraphQLFieldOverrideList
                {
                    ForceInclude = ["MissingSchema.customFields"]
                }
            },
            knownSchemaNames,
            warnings.Add);

        Assert.Contains(warnings, w => w.Contains("MissingSchema"));
    }

    private static GraphQLFieldPolicy CreatePolicy(GraphQLCodegenOptions options)
    {
        var document = LoadFixture("openapi-readonly.json");
        var index = OpenApiGraphQLFieldIndex.Build(document);
        var knownSchemaNames = new HashSet<string>(document.Components.Schemas.Keys, StringComparer.Ordinal);
        return GraphQLFieldPolicy.Create(index, options, knownSchemaNames);
    }

    private static OpenApiDocument LoadFixture(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        return OpenApiDocument.FromFileAsync(path).GetAwaiter().GetResult();
    }
}

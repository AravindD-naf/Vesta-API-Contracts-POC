using NAF.Vesta.Proxy.Codegen.Services;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class OpenApiScopeFilterTests
{
    [Fact]
    public async Task Apply_entities_null_keeps_all_paths_and_schemas()
    {
        var document = await LoadFixtureAsync();

        var result = OpenApiScopeFilter.Apply(document, entities: null);

        Assert.Contains("/loans/{loanId}", result.Document.Paths.Keys);
        Assert.Contains("/ping", result.Document.Paths.Keys);
        Assert.True(result.Document.Components.Schemas.ContainsKey("PingResponse"));
        Assert.Equal("all", OpenApiScopeFilter.GetScopeLabel(null));
    }

    [Fact]
    public async Task Apply_entities_empty_keeps_all_paths_and_schemas()
    {
        var document = await LoadFixtureAsync();

        var result = OpenApiScopeFilter.Apply(document, entities: []);

        Assert.Contains("/ping", result.Document.Paths.Keys);
        Assert.True(result.Document.Components.Schemas.ContainsKey("PingResponse"));
        Assert.Equal("all", OpenApiScopeFilter.GetScopeLabel([]));
    }

    [Fact]
    public async Task Apply_entities_loan_keeps_loan_tree_and_loan_paths()
    {
        var document = await LoadFixtureAsync();

        var result = OpenApiScopeFilter.Apply(document, entities: ["Loan"]);

        Assert.Contains("/loans/{loanId}", result.Document.Paths.Keys);
        Assert.DoesNotContain("/ping", result.Document.Paths.Keys);
        Assert.True(result.Document.Components.Schemas.ContainsKey("Loan"));
        Assert.True(result.Document.Components.Schemas.ContainsKey("Borrower"));
        Assert.True(result.Document.Components.Schemas.ContainsKey("Gadget"));
        Assert.True(result.Document.Components.Schemas.ContainsKey("Widget"));
        Assert.False(result.Document.Components.Schemas.ContainsKey("PingResponse"));
        Assert.Equal("entity:Loan", OpenApiScopeFilter.GetScopeLabel(["Loan"]));
    }

    [Fact]
    public async Task Apply_entities_borrower_keeps_borrower_subtypes_not_loan_only_types()
    {
        var document = await LoadFixtureAsync();

        var result = OpenApiScopeFilter.Apply(document, entities: ["Borrower"]);

        Assert.Contains("/borrowers/{borrowerId}", result.Document.Paths.Keys);
        Assert.DoesNotContain("/ping", result.Document.Paths.Keys);
        Assert.True(result.Document.Components.Schemas.ContainsKey("Borrower"));
        Assert.True(result.Document.Components.Schemas.ContainsKey("Widget"));
        Assert.False(result.Document.Components.Schemas.ContainsKey("Gadget"));
        Assert.False(result.Document.Components.Schemas.ContainsKey("Loan"));
    }

    [Fact]
    public async Task Apply_entities_loan_borrower_union_includes_both_subtrees()
    {
        var document = await LoadFixtureAsync();

        var result = OpenApiScopeFilter.Apply(document, entities: ["Loan", "Borrower"]);

        Assert.True(result.Document.Components.Schemas.ContainsKey("Loan"));
        Assert.True(result.Document.Components.Schemas.ContainsKey("Borrower"));
        Assert.True(result.Document.Components.Schemas.ContainsKey("Gadget"));
        Assert.True(result.Document.Components.Schemas.ContainsKey("Widget"));
        Assert.Equal("entity:Loan,Borrower", OpenApiScopeFilter.GetScopeLabel(["Loan", "Borrower"]));
    }

    [Fact]
    public async Task Apply_entities_unknown_reports_unknown_entity_names()
    {
        var document = await LoadFixtureAsync();

        var result = OpenApiScopeFilter.Apply(document, entities: ["NotARealEntity"]);

        Assert.Contains("NotARealEntity", result.UnknownEntities);
        Assert.False(result.Document.Components.Schemas.ContainsKey("Loan"));
    }

    private static async Task<OpenApiDocument> LoadFixtureAsync()
    {
        var fixturePath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "minimal-openapi.json"));

        var json = await File.ReadAllTextAsync(fixturePath);
        return await OpenApiDocument.FromJsonAsync(json);
    }
}

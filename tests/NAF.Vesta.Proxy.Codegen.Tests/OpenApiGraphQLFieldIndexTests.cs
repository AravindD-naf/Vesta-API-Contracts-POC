using NAF.Vesta.Proxy.Codegen.Options;
using NAF.Vesta.Proxy.Codegen.Services;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class OpenApiGraphQLFieldIndexTests
{
    [Fact]
    public void Build_indexes_read_only_and_write_only_properties()
    {
        var document = LoadFixture("openapi-readonly.json");
        var index = OpenApiGraphQLFieldIndex.Build(document);

        Assert.True(index.TryGetFlags("Loan", "closingDate", out var closingDate));
        Assert.True(closingDate.ReadOnly);
        Assert.False(closingDate.WriteOnly);

        Assert.True(index.TryGetFlags("Loan", "closingDateEstimate", out var closingDateEstimate));
        Assert.False(closingDateEstimate.ReadOnly);
        Assert.False(closingDateEstimate.WriteOnly);

        Assert.True(index.TryGetFlags("CollectionItem", "$action", out var action));
        Assert.False(action.ReadOnly);
        Assert.True(action.WriteOnly);
    }

    private static OpenApiDocument LoadFixture(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        return OpenApiDocument.FromFileAsync(path).GetAwaiter().GetResult();
    }
}

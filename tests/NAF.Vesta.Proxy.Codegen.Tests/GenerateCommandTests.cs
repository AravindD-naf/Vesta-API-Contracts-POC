using System.Text.Json;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class GenerateCommandTests
{
    [Fact]
    public async Task Generate_creates_manifest_models_and_client()
    {
        using var context = new CodegenCliTestContext();

        var exitCode = await context.GenerateAsync(entities: ["Loan"]);

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(Path.Combine(context.OutputDirectory, ".codegen-manifest.json")));
        Assert.True(File.Exists(Path.Combine(context.OutputDirectory, "Models", "Loan.cs")));
        Assert.True(File.Exists(Path.Combine(context.OutputDirectory, "Models", "Borrower.cs")));
        Assert.True(File.Exists(Path.Combine(context.OutputDirectory, "Clients", "VestaApiClient.cs")));

        var clientSource = await File.ReadAllTextAsync(
            Path.Combine(context.OutputDirectory, "Clients", "VestaApiClient.cs"));

        Assert.Contains("interface IVestaApiClient", clientSource);

        var loanSource = await File.ReadAllTextAsync(Path.Combine(context.OutputDirectory, "Models", "Loan.cs"));
        Assert.Contains("namespace NAF.Vesta.Proxy.Generated.Models", loanSource);
        Assert.Contains("[global::HotChocolate.GraphQLIgnore]", loanSource);
    }

    [Fact]
    public async Task Generate_entity_scope_excludes_non_loan_operations()
    {
        using var context = new CodegenCliTestContext();

        var exitCode = await context.GenerateAsync(entities: ["Loan"]);

        Assert.Equal(0, exitCode);

        var clientSource = await File.ReadAllTextAsync(
            Path.Combine(context.OutputDirectory, "Clients", "VestaApiClient.cs"));

        Assert.Contains("GetLoanAsync", clientSource);
        Assert.DoesNotContain("PingAsync", clientSource);
        Assert.DoesNotContain("XApiVersion", clientSource);
    }

    [Fact]
    public async Task Generate_excludes_x_api_version_header_models()
    {
        using var context = new CodegenCliTestContext();

        var exitCode = await context.GenerateAsync(entities: ["Loan"]);

        Assert.Equal(0, exitCode);

        var modelFiles = Directory.GetFiles(
            Path.Combine(context.OutputDirectory, "Models"),
            "XApiVersion*.cs",
            SearchOption.TopDirectoryOnly);

        Assert.Empty(modelFiles);

        var clientSource = await File.ReadAllTextAsync(
            Path.Combine(context.OutputDirectory, "Clients", "VestaApiClient.cs"));

        Assert.DoesNotContain("XApiVersion", clientSource);
    }

    [Fact]
    public async Task Generate_all_entities_includes_non_loan_operations()
    {
        using var context = new CodegenCliTestContext();

        var exitCode = await context.GenerateAsync(entities: null);

        Assert.Equal(0, exitCode);

        var clientSource = await File.ReadAllTextAsync(
            Path.Combine(context.OutputDirectory, "Clients", "VestaApiClient.cs"));

        Assert.Contains("GetLoanAsync", clientSource);
        Assert.Contains("PingAsync", clientSource);
    }

    [Fact]
    public async Task Generate_writes_manifest_with_entity_scope_label()
    {
        using var context = new CodegenCliTestContext();

        var exitCode = await context.GenerateAsync(entities: ["Loan"]);

        Assert.Equal(0, exitCode);

        await using var stream = File.OpenRead(Path.Combine(context.OutputDirectory, ".codegen-manifest.json"));
        using var document = await JsonDocument.ParseAsync(stream);

        Assert.Equal("entity:Loan", document.RootElement.GetProperty("scope").GetString());
        Assert.Equal("26.3", document.RootElement.GetProperty("apiVersion").GetString());
        Assert.True(document.RootElement.GetProperty("files").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Generate_full_flag_still_generates_all_entities()
    {
        using var context = new CodegenCliTestContext();

        var exitCode = await context.RunAsync("generate", "-o", context.OutputDirectory, "--quiet", "--full");

        Assert.Equal(0, exitCode);

        await using var stream = File.OpenRead(Path.Combine(context.OutputDirectory, ".codegen-manifest.json"));
        using var document = await JsonDocument.ParseAsync(stream);

        Assert.Equal("all", document.RootElement.GetProperty("scope").GetString());
    }
}

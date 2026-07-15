using Microsoft.Extensions.Configuration;
using NAF.Vesta.Proxy.Codegen.Configuration;
using NAF.Vesta.Proxy.Codegen.Commands.Generate;
using NAF.Vesta.Proxy.Codegen.Options;
using NAF.Vesta.Proxy.Codegen.Services;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class CommandConfigurationTests
{
    [Fact]
    public void MergeGenerateSettings_uses_config_entities_when_cli_flags_absent()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Generate:Entities:0"] = "Loan",
            ["Generate:Entities:1"] = "Borrower",
            ["Generate:Quiet"] = "true"
        });

        var cli = new GenerateSettings();

        var effective = CommandConfiguration.MergeGenerateSettings(configuration, cli);

        Assert.Equal(["Loan", "Borrower"], effective.Entities);
        Assert.True(effective.Quiet);
    }

    [Fact]
    public void MergeGenerateSettings_cli_entities_overrides_config()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Generate:Entities:0"] = "Loan"
        });

        var cli = new GenerateSettings { Entities = "Borrower" };

        var effective = CommandConfiguration.MergeGenerateSettings(configuration, cli);

        Assert.Equal(["Borrower"], effective.Entities);
    }

    [Fact]
    public void MergeGenerateSettings_cli_full_overrides_config_entities()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Generate:Entities:0"] = "Loan"
        });

        var cli = new GenerateSettings { Full = true };

        var effective = CommandConfiguration.MergeGenerateSettings(configuration, cli);

        Assert.Null(effective.Entities);
    }

    [Fact]
    public void MergeGenerateSettings_empty_config_entities_means_all()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>());

        var cli = new GenerateSettings();

        var effective = CommandConfiguration.MergeGenerateSettings(configuration, cli);

        Assert.Null(effective.Entities);
    }

    [Fact]
    public void ParseEntities_asterisk_means_all()
    {
        Assert.Null(CommandConfiguration.ParseEntities("*"));
    }

    [Fact]
    public void ParseEntities_splits_comma_separated_values()
    {
        Assert.Equal(["Loan", "Borrower"], CommandConfiguration.ParseEntities("Loan, Borrower"));
    }

    [Fact]
    public void MergeGenerateSettings_environment_overrides_json()
    {
        var previous = Environment.GetEnvironmentVariable("Generate__Quiet");
        Environment.SetEnvironmentVariable("Generate__Quiet", "true");

        try
        {
            var configuration = BuildConfiguration(new Dictionary<string, string?>
            {
                ["Generate:Quiet"] = "false"
            });

            var cli = new GenerateSettings();

            var effective = CommandConfiguration.MergeGenerateSettings(configuration, cli);

            Assert.True(effective.Quiet);
        }
        finally
        {
            Environment.SetEnvironmentVariable("Generate__Quiet", previous);
        }
    }

    [Fact]
    public void ResolveOutputPath_cli_output_takes_precedence_over_vesta_output_path()
    {
        var cliPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var options = new VestaCodegenOptions { OutputPath = "configured-output" };

        var resolved = CommandConfiguration.ResolveOutputPath(cliPath, options);

        Assert.Equal(Path.GetFullPath(cliPath), resolved);
    }

    [Fact]
    public void ResolveOutputPath_uses_vesta_output_path_when_cli_missing()
    {
        var options = new VestaCodegenOptions { OutputPath = "custom-output" };

        var resolved = CommandConfiguration.ResolveOutputPath(null, options);

        var expected = Path.GetFullPath(
            Path.Combine(CodegenOutputLocator.ResolveCodegenProjectPath(), "custom-output"));

        Assert.Equal(expected, resolved);
    }

    private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .AddEnvironmentVariables()
            .Build();
}

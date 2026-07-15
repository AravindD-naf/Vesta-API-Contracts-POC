using Microsoft.Extensions.Configuration;
using NAF.Vesta.Proxy.Codegen.Commands.Clean;
using NAF.Vesta.Proxy.Codegen.Commands.Generate;
using NAF.Vesta.Proxy.Codegen.Options;
using NAF.Vesta.Proxy.Codegen.Services;
using Spectre.Console.Cli;

namespace NAF.Vesta.Proxy.Codegen.Configuration;

internal static class CommandConfiguration
{
    public static IConfiguration BuildConfiguration()
        => new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .AddUserSecrets<Program>(optional: true)
            .Build();

    public static VestaCodegenOptions GetVestaOptions(IConfiguration configuration)
        => configuration.GetSection(VestaCodegenOptions.SectionName).Get<VestaCodegenOptions>()
           ?? new VestaCodegenOptions();

    public static EffectiveGenerateSettings MergeGenerateSettings(
        IConfiguration configuration,
        GenerateSettings cli,
        CommandContext context)
        => MergeGenerateSettings(configuration, cli);

    public static EffectiveGenerateSettings MergeGenerateSettings(
        IConfiguration configuration,
        GenerateSettings cli)
    {
        var fromConfig = configuration.GetSection(GenerateCommandOptions.SectionName).Get<GenerateCommandOptions>()
                         ?? new GenerateCommandOptions();

        var entities = ResolveEntities(cli, fromConfig.Entities);

        return new EffectiveGenerateSettings(
            Entities: entities,
            Quiet: cli.Quiet ?? fromConfig.Quiet,
            Output: cli.Output);
    }

    public static EffectiveCleanSettings MergeCleanSettings(
        IConfiguration configuration,
        CleanSettings cli,
        CommandContext context)
        => MergeCleanSettings(configuration, cli);

    public static EffectiveCleanSettings MergeCleanSettings(
        IConfiguration configuration,
        CleanSettings cli)
    {
        var fromConfig = configuration.GetSection(CleanCommandOptions.SectionName).Get<CleanCommandOptions>()
                         ?? new CleanCommandOptions();

        return new EffectiveCleanSettings(
            Quiet: cli.Quiet ?? fromConfig.Quiet,
            Output: cli.Output);
    }

    public static string ResolveOutputPath(string? cliOutput, VestaCodegenOptions options)
        => CodegenOutputLocator.ResolveGeneratedRoot(cliOutput, options.OutputPath);

    internal static IReadOnlyList<string>? ParseEntities(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (value.Trim() == "*")
        {
            return null;
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToArray();
    }

    private static IReadOnlyList<string>? ResolveEntities(GenerateSettings cli, string[]? configEntities)
    {
        if (cli.Full == true)
        {
            return null;
        }

        if (cli.Entities is not null)
        {
            return ParseEntities(cli.Entities);
        }

        if (configEntities is null or { Length: 0 })
        {
            return null;
        }

        return configEntities;
    }
}

internal sealed record EffectiveGenerateSettings(
    IReadOnlyList<string>? Entities,
    bool Quiet,
    string? Output);

internal sealed record EffectiveCleanSettings(bool Quiet, string? Output);

internal sealed class GenerateCommandOptions
{
    public const string SectionName = "Generate";

    public string[]? Entities { get; init; }

    public bool Quiet { get; init; }

    public GraphQLCodegenOptions GraphQL { get; init; } = new();
}

internal sealed class CleanCommandOptions
{
    public const string SectionName = "Clean";

    public bool Quiet { get; init; }
}

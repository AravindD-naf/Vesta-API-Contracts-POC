using System.ComponentModel;
using Spectre.Console.Cli;

namespace NAF.Vesta.Proxy.Codegen.Commands.Generate;

internal sealed class GenerateSettings : CommandSettings
{
    [CommandOption("--entities")]
    [Description("Comma-separated root entity schema names to generate (with subtypes). Use * for all. Overrides Generate:Entities.")]
    public string? Entities { get; init; }

    [CommandOption("--full")]
    [Description("Deprecated. Generate all schemas and operations. Equivalent to --entities *.")]
    public bool? Full { get; init; }

    [CommandOption("--quiet")]
    [Description("Suppress progress UI; emit errors and final summary only.")]
    public bool? Quiet { get; init; }

    [CommandOption("-o|--output")]
    [Description("Output folder for generated files. Overrides Vesta:OutputPath. Relative paths use the current working directory.")]
    public string? Output { get; init; }
}

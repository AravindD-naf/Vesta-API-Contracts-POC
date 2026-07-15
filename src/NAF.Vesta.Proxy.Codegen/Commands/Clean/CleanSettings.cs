using System.ComponentModel;
using Spectre.Console.Cli;

namespace NAF.Vesta.Proxy.Codegen.Commands.Clean;

internal sealed class CleanSettings : CommandSettings
{
    [CommandOption("--quiet")]
    [Description("Suppress progress UI; emit errors and final summary only.")]
    public bool? Quiet { get; init; }

    [CommandOption("-o|--output")]
    [Description("Output folder for generated files. Overrides Vesta:OutputPath. Relative paths use the current working directory.")]
    public string? Output { get; init; }
}

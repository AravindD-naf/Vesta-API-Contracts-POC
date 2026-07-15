using NAF.Vesta.Proxy.Codegen.Services;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class CodegenOutputLocatorTests
{
    [Fact]
    public void ResolveGeneratedRoot_cli_path_takes_precedence()
    {
        var cliPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        var resolved = CodegenOutputLocator.ResolveGeneratedRoot(cliPath, configuredOutputPath: "ignored");

        Assert.Equal(Path.GetFullPath(cliPath), resolved);
    }

    [Fact]
    public void ResolveGeneratedRoot_uses_configured_path_when_cli_missing()
    {
        var resolved = CodegenOutputLocator.ResolveGeneratedRoot(
            cliOutputPath: null,
            configuredOutputPath: "custom-output");

        var expected = Path.GetFullPath(
            Path.Combine(CodegenOutputLocator.ResolveCodegenProjectPath(), "custom-output"));

        Assert.Equal(expected, resolved);
    }

    [Fact]
    public void ResolveGeneratedRoot_defaults_to_generated_project()
    {
        var resolved = CodegenOutputLocator.ResolveGeneratedRoot(null, null);

        Assert.Equal(CodegenOutputLocator.ResolveGeneratedProjectPath(), resolved);
    }
}

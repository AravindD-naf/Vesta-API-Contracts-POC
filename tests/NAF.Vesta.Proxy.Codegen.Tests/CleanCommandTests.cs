namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class CleanCommandTests
{
    [Fact]
    public async Task Clean_removes_generated_files()
    {
        using var context = new CodegenCliTestContext();

        var generateExitCode = await context.GenerateAsync();
        Assert.Equal(0, generateExitCode);
        Assert.True(Directory.Exists(Path.Combine(context.OutputDirectory, "Models")));

        var cleanExitCode = await context.CleanAsync();

        Assert.Equal(0, cleanExitCode);
        Assert.False(File.Exists(Path.Combine(context.OutputDirectory, ".codegen-manifest.json")));
        Assert.False(Directory.Exists(Path.Combine(context.OutputDirectory, "Models")));
        Assert.False(Directory.Exists(Path.Combine(context.OutputDirectory, "Clients")));
    }

    [Fact]
    public async Task Clean_without_manifest_uses_fallback_when_output_exists()
    {
        using var context = new CodegenCliTestContext();

        var orphanPath = Path.Combine(context.OutputDirectory, "Models", "Orphan.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(orphanPath)!);
        await File.WriteAllTextAsync(orphanPath, "// orphan");

        var cleanExitCode = await context.CleanAsync();

        Assert.Equal(0, cleanExitCode);
        Assert.False(File.Exists(orphanPath));
    }
}

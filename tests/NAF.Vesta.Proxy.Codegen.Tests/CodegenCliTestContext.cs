using NAF.Vesta.Proxy.Codegen;

namespace NAF.Vesta.Proxy.Codegen.Tests;

internal sealed class CodegenCliTestContext : IDisposable
{
    private readonly string? _previousOpenApiUrl;

    public CodegenCliTestContext()
    {
        OutputDirectory = Path.Combine(
            Path.GetTempPath(),
            "vesta-codegen-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(OutputDirectory);

        OpenApiFixturePath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "minimal-openapi.json"));

        _previousOpenApiUrl = Environment.GetEnvironmentVariable("Vesta__OpenApiUrl");
        Environment.SetEnvironmentVariable("Vesta__OpenApiUrl", OpenApiFixturePath);
    }

    public string OutputDirectory { get; }

    public string OpenApiFixturePath { get; }

    public Task<int> RunAsync(params string[] args)
        => CodegenCommandApp.Create().RunAsync(args);

    public Task<int> GenerateAsync(IReadOnlyList<string>? entities = null)
    {
        var args = new List<string> { "generate", "-o", OutputDirectory, "--quiet" };

        if (entities is null)
        {
            args.Add("--entities");
            args.Add("*");
        }
        else
        {
            args.Add("--entities");
            args.Add(string.Join(",", entities));
        }

        return RunAsync(args.ToArray());
    }

    public Task<int> CleanAsync()
        => RunAsync("clean", "-o", OutputDirectory, "--quiet");

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("Vesta__OpenApiUrl", _previousOpenApiUrl);

        if (Directory.Exists(OutputDirectory))
        {
            Directory.Delete(OutputDirectory, recursive: true);
        }
    }
}

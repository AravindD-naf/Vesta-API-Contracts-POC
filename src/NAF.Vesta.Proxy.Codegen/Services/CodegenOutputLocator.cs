namespace NAF.Vesta.Proxy.Codegen.Services;

internal static class CodegenOutputLocator
{
    public const string CodegenProjectFolderName = "NAF.Vesta.Proxy.Codegen";
    public const string GeneratedProjectFolderName = "NAF.Vesta.Proxy.Generated";
    public const string DefaultGeneratedRelativePath = "../NAF.Vesta.Proxy.Generated";

    public static string ResolveCodegenProjectPath()
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null)
        {
            var direct = Path.Combine(dir, CodegenProjectFolderName);
            if (Directory.Exists(direct))
            {
                return direct;
            }

            var underSrc = Path.Combine(dir, "src", CodegenProjectFolderName);
            if (Directory.Exists(underSrc))
            {
                return underSrc;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException(
            $"Could not locate {CodegenProjectFolderName} project directory.");
    }

    public static string ResolveGeneratedProjectPath()
    {
        var codegenPath = ResolveCodegenProjectPath();
        var sibling = Path.Combine(Directory.GetParent(codegenPath)!.FullName, GeneratedProjectFolderName);
        if (!Directory.Exists(sibling))
        {
            throw new InvalidOperationException(
                $"Could not locate {GeneratedProjectFolderName} project directory at {sibling}.");
        }

        return sibling;
    }

    public static string ResolveGeneratedRoot(string? cliOutputPath, string? configuredOutputPath)
    {
        if (!string.IsNullOrWhiteSpace(cliOutputPath))
        {
            return Path.GetFullPath(cliOutputPath);
        }

        if (!string.IsNullOrWhiteSpace(configuredOutputPath))
        {
            return Path.IsPathRooted(configuredOutputPath)
                ? Path.GetFullPath(configuredOutputPath)
                : Path.GetFullPath(Path.Combine(ResolveCodegenProjectPath(), configuredOutputPath));
        }

        return ResolveGeneratedProjectPath();
    }
}

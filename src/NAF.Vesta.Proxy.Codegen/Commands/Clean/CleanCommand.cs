using NAF.Vesta.Proxy.Codegen.Configuration;
using NAF.Vesta.Proxy.Codegen.Services;
using NAF.Vesta.Proxy.Codegen.Ui;
using Spectre.Console.Cli;

namespace NAF.Vesta.Proxy.Codegen.Commands.Clean;

internal sealed class CleanCommand : AsyncCommand<CleanSettings>
{
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        CleanSettings settings,
        CancellationToken cancellationToken)
    {
        var configuration = CommandConfiguration.BuildConfiguration();
        var options = CommandConfiguration.GetVestaOptions(configuration);
        var effective = CommandConfiguration.MergeCleanSettings(configuration, settings, context);

        var ui = new ConsoleUi(effective.Quiet);

        try
        {
            ui.WriteBanner();

            var generatedRoot = CommandConfiguration.ResolveOutputPath(effective.Output, options);
            ui.WriteRunContext("clean", "n/a", generatedRoot);

            var deletedFiles = new List<string>();
            var directoriesRemoved = 0;
            var usedFallback = false;
            var manifestDeleted = false;

            await ui.WithStatusAsync("Reading codegen manifest...", async () =>
            {
                var manifest = await CodegenManifest.ReadAsync(generatedRoot, cancellationToken);

                if (manifest is not null)
                {
                    foreach (var relativePath in manifest.Files)
                    {
                        var fullPath = Path.Combine(generatedRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(fullPath))
                        {
                            File.Delete(fullPath);
                            deletedFiles.Add(relativePath);
                        }
                    }

                    var manifestPath = CodegenManifest.GetManifestPath(generatedRoot);
                    if (File.Exists(manifestPath))
                    {
                        File.Delete(manifestPath);
                        manifestDeleted = true;
                    }
                }
                else
                {
                    usedFallback = true;
                    if (Directory.Exists(generatedRoot))
                    {
                        foreach (var file in Directory.EnumerateFiles(generatedRoot, "*", SearchOption.AllDirectories))
                        {
                            var relative = Path.GetRelativePath(generatedRoot, file).Replace('\\', '/');
                            File.Delete(file);
                            deletedFiles.Add(relative);
                        }
                    }
                }
            });

            foreach (var directory in new[]
                     {
                         Path.Combine(generatedRoot, "Models"),
                         Path.Combine(generatedRoot, "Clients"),
                         generatedRoot
                     })
            {
                if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
                {
                    Directory.Delete(directory);
                    directoriesRemoved++;
                }
            }

            ui.WriteDeletedFiles(deletedFiles);
            ui.WriteCleanSummary(deletedFiles.Count, directoriesRemoved, manifestDeleted, usedFallback);
            return 0;
        }
        catch (Exception ex)
        {
            ui.WriteError(ex);
            return 1;
        }
    }
}

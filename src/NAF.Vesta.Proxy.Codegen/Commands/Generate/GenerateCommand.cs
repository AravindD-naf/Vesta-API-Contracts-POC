using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using NAF.Vesta.Proxy.Codegen.Configuration;
using NAF.Vesta.Proxy.Codegen.Services;
using NAF.Vesta.Proxy.Codegen.Ui;
using Spectre.Console.Cli;

namespace NAF.Vesta.Proxy.Codegen.Commands.Generate;

internal sealed class GenerateCommand : AsyncCommand<GenerateSettings>
{
    private static readonly Regex FooterPragmaRegex = new(
        @"#pragma warning restore\s+\d+",
        RegexOptions.Compiled);
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        GenerateSettings settings,
        CancellationToken cancellationToken)
    {
        var configuration = CommandConfiguration.BuildConfiguration();
        var options = CommandConfiguration.GetVestaOptions(configuration);
        var effective = CommandConfiguration.MergeGenerateSettings(configuration, settings, context);

        var ui = new ConsoleUi(effective.Quiet);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            ui.WriteBanner();

            await ui.WithStatusAsync(
                "Loading configuration...",
                () => Task.CompletedTask);

            var scopeLabel = OpenApiScopeFilter.GetScopeLabel(effective.Entities);
            var openApiHost = GetHostOnly(options.OpenApiUrl);
            var generatedRoot = CommandConfiguration.ResolveOutputPath(effective.Output, options);
            ui.WriteRunContext(scopeLabel, openApiHost, generatedRoot);

            var loader = new OpenApiDocumentLoader();
            var (document, statusCode) = await ui.WithStatusAsync(
                $"Fetching OpenAPI from {openApiHost}...",
                () => loader.LoadAsync(options, cancellationToken));

            if (statusCode is not null && !effective.Quiet)
            {
                ui.WriteInfo($"OpenAPI fetch completed with HTTP {statusCode}.");
            }

            var filterResult = await ui.WithStatusAsync(
                "Filtering OpenAPI scope...",
                () => Task.FromResult(OpenApiScopeFilter.Apply(document, effective.Entities)));

            if (filterResult.UnknownEntities.Count > 0 && !effective.Quiet)
            {
                ui.WriteInfo(
                    $"Unknown entity schema names (skipped): {string.Join(", ", filterResult.UnknownEntities)}.");
            }

            if (!effective.Quiet)
            {
                ui.WriteInfo(
                    $"Scope filter: {filterResult.PathCount} paths, {filterResult.SchemaCount} schemas.");
            }

            var migrationChangelog = OpenApiMigrationChangelogExtractor.Extract(
                document.Info.Description,
                options.ApiVersion);

            var generateOptions = configuration.GetSection(GenerateCommandOptions.SectionName).Get<GenerateCommandOptions>()
                                  ?? new GenerateCommandOptions();

            var graphQlIndex = OpenApiGraphQLFieldIndex.Build(filterResult.Document);
            var knownSchemaNames = new HashSet<string>(
                filterResult.Document.Components.Schemas.Keys,
                StringComparer.Ordinal);
            var graphQlPolicy = GraphQLFieldPolicy.Create(
                graphQlIndex,
                generateOptions.GraphQL,
                knownSchemaNames,
                warning =>
                {
                    if (!effective.Quiet)
                    {
                        ui.WriteInfo(warning);
                    }
                });

            var generator = new VestaCodeGenerator();
            var generationResult = await ui.WithStatusAsync(
                "Generating HttpClient and models...",
                () => Task.FromResult(generator.Generate(filterResult.Document, graphQlPolicy)));

            var writtenFiles = new List<string>();

            await ui.WithProgressAsync(
                "Writing generated files",
                generationResult.Files.Count,
                async report =>
                {
                    foreach (var file in generationResult.Files)
                    {
                        var fullPath = Path.Combine(generatedRoot, file.RelativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                        await File.WriteAllTextAsync(
                            fullPath,
                            SanitizeGeneratedContent(file.Content),
                            cancellationToken);

                        var fileName = Path.GetFileName(file.RelativePath);
                        report($"[green]{fileName}[/]");
                        writtenFiles.Add(file.RelativePath.Replace('\\', '/'));
                    }

                    return 0;
                });

            var manifest = new CodegenManifest
            {
                GeneratedAt = DateTimeOffset.UtcNow,
                OpenApiUrl = options.OpenApiUrl,
                ApiVersion = options.ApiVersion,
                Scope = scopeLabel,
                Files = writtenFiles
            };

            await manifest.WriteAsync(generatedRoot, cancellationToken);

            stopwatch.Stop();
            ui.WriteGenerateSummary(
                generationResult.ModelCount,
                generationResult.ClientOperationCount,
                generationResult.GraphQlIgnoreCount,
                generationResult.GraphQlAnyTypeCount,
                generationResult.GraphQlIgnoreInputCount,
                generationResult.GraphQlIgnoreOutputCount,
                options.ApiVersion,
                generatedRoot,
                stopwatch.Elapsed);

            ui.WriteMigrationChangelog(migrationChangelog);

            if (!effective.Quiet)
            {
                ui.WriteInfo($"Manifest: {CodegenManifest.GetManifestPath(generatedRoot)}");
            }

            return 0;
        }
        catch (Exception ex)
        {
            ui.WriteError(ex);
            return 1;
        }
    }

    private static string GetHostOnly(string openApiUrl)
    {
        if (Uri.TryCreate(openApiUrl, UriKind.Absolute, out var uri))
        {
            return uri.Host;
        }

        return Path.GetFileName(openApiUrl);
    }

    private static string SanitizeGeneratedContent(string content)
    {
        var matches = FooterPragmaRegex.Matches(content);
        if (matches.Count == 0)
        {
            return content;
        }

        var footerStart = matches[^1].Index;
        for (var i = matches.Count - 2; i >= 0; i--)
        {
            if (matches[i + 1].Index - matches[i].Index > 64)
            {
                break;
            }

            footerStart = matches[i].Index;
        }

        var lineStart = content.LastIndexOf('\n', footerStart - 1);
        content = lineStart >= 0 ? content[..lineStart] : content[..footerStart];
        content = content.TrimEnd();

        var lastNewline = content.LastIndexOf('\n');
        if (lastNewline >= 0 && content[(lastNewline + 1)..].Trim() == "}")
        {
            var beforeLastBrace = content[..lastNewline].TrimEnd();
            var previousNewline = beforeLastBrace.LastIndexOf('\n');
            var previousLine = previousNewline >= 0
                ? beforeLastBrace[(previousNewline + 1)..].Trim()
                : beforeLastBrace.Trim();

            if (previousLine == "}")
            {
                content = beforeLastBrace;
            }
        }

        return content;
    }
}

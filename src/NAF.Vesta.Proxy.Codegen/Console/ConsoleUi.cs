using NAF.Vesta.Proxy.Codegen.Services;
using Spectre.Console;

namespace NAF.Vesta.Proxy.Codegen.Ui;

internal sealed class ConsoleUi
{
    private readonly bool _quiet;

    public ConsoleUi(bool quiet)
    {
        _quiet = quiet;
    }

    public void WriteBanner()
    {
        if (_quiet)
        {
            return;
        }

        AnsiConsole.Write(new FigletText("Vesta Codegen").Color(Color.Blue));
    }

    public void WriteRunContext(string scope, string openApiHost, string apiProjectPath)
    {
        if (_quiet)
        {
            return;
        }

        var panel = new Panel(
            new Markup(
                $"[blue]Scope[/]: {Markup.Escape(scope)}\n" +
                $"[blue]OpenAPI[/]: {Markup.Escape(openApiHost)}\n" +
                $"[blue]Target[/]: {Markup.Escape(apiProjectPath)}"))
        {
            Header = new PanelHeader("Run context"),
            Border = BoxBorder.Rounded
        };

        AnsiConsole.Write(panel);
    }

    public async Task<T> WithStatusAsync<T>(string message, Func<Task<T>> action)
    {
        if (_quiet)
        {
            return await action();
        }

        return await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .StartAsync(message, async _ => await action());
    }

    public async Task WithStatusAsync(string message, Func<Task> action)
    {
        if (_quiet)
        {
            await action();
            return;
        }

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .StartAsync(message, async _ => await action());
    }

    public async Task<T> WithProgressAsync<T>(
        string title,
        int total,
        Func<Action<string>, Task<T>> action)
    {
        if (_quiet || total <= 0)
        {
            return await action(_ => { });
        }

        return await AnsiConsole.Progress()
            .AutoClear(false)
            .HideCompleted(false)
            .Columns(
            [
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new SpinnerColumn()
            ])
            .StartAsync(async ctx =>
            {
                var task = ctx.AddTask(title, maxValue: total);
                return await action(description =>
                {
                    task.Description = description;
                    task.Increment(1);
                });
            });
    }

    public void WriteMigrationChangelog(IReadOnlyList<OpenApiMigrationChangelogExtractor.MigrationChangelogSection> sections)
    {
        if (_quiet || sections.Count == 0)
        {
            return;
        }

        foreach (var section in sections)
        {
            var panel = new Panel(new Markup(Markup.Escape(section.Body)))
            {
                Header = new PanelHeader($"Migrating from {section.FromVersion} to {section.ToVersion}"),
                Border = BoxBorder.Rounded,
                Expand = true
            };

            AnsiConsole.Write(panel);
        }
    }

    public void WriteGenerateSummary(
        int modelCount,
        int operationCount,
        int graphQlIgnoreCount,
        int graphQlAnyTypeCount,
        int graphQlIgnoreInputCount,
        int graphQlIgnoreOutputCount,
        string apiVersion,
        string outputPath,
        TimeSpan elapsed)
    {
        if (_quiet)
        {
            AnsiConsole.MarkupLine(
                $"[green]Done[/] apiVersion={Markup.Escape(apiVersion)} models={modelCount} operations={operationCount} path={Markup.Escape(outputPath)}");
            return;
        }

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Metric");
        table.AddColumn("Value");
        table.AddRow("API version", Markup.Escape(apiVersion));
        table.AddRow("Models", modelCount.ToString());
        table.AddRow("Client operations", operationCount.ToString());
        table.AddRow("GraphQLIgnore props", graphQlIgnoreCount.ToString());
        table.AddRow("AnyType props", graphQlAnyTypeCount.ToString());
        table.AddRow("GraphQLIgnoreInput props", graphQlIgnoreInputCount.ToString());
        table.AddRow("GraphQLIgnoreOutput props", graphQlIgnoreOutputCount.ToString());
        table.AddRow("Output", Markup.Escape(outputPath));
        table.AddRow("Elapsed", elapsed.ToString(@"mm\:ss\.fff"));

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[green]Done![/]");
    }

    public void WriteCleanSummary(
        int filesRemoved,
        int directoriesRemoved,
        bool manifestDeleted,
        bool usedFallback)
    {
        if (_quiet)
        {
            AnsiConsole.MarkupLine($"[green]Clean complete[/] files={filesRemoved}");
            return;
        }

        if (usedFallback)
        {
            AnsiConsole.MarkupLine("[yellow]Warning:[/] manifest not found; removed Generated/ tree via fallback.");
        }

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Metric");
        table.AddColumn("Value");
        table.AddRow("Files removed", filesRemoved.ToString());
        table.AddRow("Directories removed", directoriesRemoved.ToString());
        table.AddRow("Manifest deleted", manifestDeleted ? "yes" : "no");

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[green]Clean complete[/]");
    }

    public void WriteDeletedFiles(IReadOnlyList<string> relativePaths)
    {
        if (_quiet || relativePaths.Count == 0)
        {
            return;
        }

        const int maxVisible = 20;
        var tree = new Tree("[blue]Deleted files[/]");

        foreach (var path in relativePaths.Take(maxVisible))
        {
            tree.AddNode(Markup.Escape(path));
        }

        if (relativePaths.Count > maxVisible)
        {
            tree.AddNode($"[dim]... and {relativePaths.Count - maxVisible} more[/]");
        }

        AnsiConsole.Write(tree);
    }

    public void WriteInfo(string message)
    {
        if (_quiet)
        {
            return;
        }

        AnsiConsole.MarkupLine($"[blue]{Markup.Escape(message)}[/]");
    }

    public void WriteError(Exception exception)
    {
        if (_quiet)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(exception.Message)}[/]");
            return;
        }

        AnsiConsole.WriteException(exception);
    }
}

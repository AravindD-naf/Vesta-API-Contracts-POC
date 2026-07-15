using System.Text.RegularExpressions;

namespace NAF.Vesta.Proxy.Codegen.Services;

internal static partial class OpenApiMigrationChangelogExtractor
{
    public sealed record MigrationChangelogSection(string FromVersion, string ToVersion, string Body);

    public static IReadOnlyList<MigrationChangelogSection> Extract(string? description, string apiVersion)
    {
        if (string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(apiVersion))
        {
            return [];
        }

        var sections = new List<MigrationChangelogSection>();

        foreach (Match match in DetailsBlockRegex().Matches(description))
        {
            TryAddSection(sections, match.Value, apiVersion);
        }

        foreach (Match match in MarkdownSectionRegex().Matches(description))
        {
            TryAddSection(sections, match.Value, apiVersion, match.Groups[1].Value, match.Groups[2].Value);
        }

        return sections
            .GroupBy(section => $"{section.FromVersion}\0{section.ToVersion}", StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderByDescending(section => section.FromVersion, StringComparer.Ordinal)
            .ToArray();
    }

    private static void TryAddSection(
        List<MigrationChangelogSection> sections,
        string block,
        string apiVersion,
        string? fromVersion = null,
        string? toVersion = null)
    {
        var headerMatch = MigratingHeaderRegex().Match(block);
        if (!headerMatch.Success)
        {
            return;
        }

        fromVersion ??= headerMatch.Groups[1].Value;
        toVersion ??= headerMatch.Groups[2].Value;

        if (!string.Equals(toVersion, apiVersion, StringComparison.Ordinal))
        {
            return;
        }

        sections.Add(new MigrationChangelogSection(
            fromVersion,
            toVersion,
            NormalizeMigrationBody(block)));
    }

    private static string NormalizeMigrationBody(string block)
    {
        var text = HtmlTagRegex().Replace(block, string.Empty);
        text = text.Replace("&nbsp;", " ", StringComparison.Ordinal);
        return text.Trim();
    }

    [GeneratedRegex(
        @"<details>\s*<summary[^>]*>.*?Migrating from\s+([0-9.]+)\s+to\s+([0-9.]+).*?</summary>\s*(.*?)</details>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex DetailsBlockRegex();

    [GeneratedRegex(
        @"##\s*Migrating from\s+([0-9.]+)\s+to\s+([0-9.]+)\s*\n(.*?)(?=\n##\s|\z)",
        RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex MarkdownSectionRegex();

    [GeneratedRegex(
        @"Migrating from\s+([0-9.]+)\s+to\s+([0-9.]+)",
        RegexOptions.IgnoreCase)]
    private static partial Regex MigratingHeaderRegex();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();
}

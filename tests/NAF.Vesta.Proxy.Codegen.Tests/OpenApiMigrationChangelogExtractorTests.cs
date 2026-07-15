using NAF.Vesta.Proxy.Codegen.Services;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class OpenApiMigrationChangelogExtractorTests
{
    [Fact]
    public void Extract_returns_sections_migrating_to_configured_api_version()
    {
        var sections = OpenApiMigrationChangelogExtractor.Extract(
            BuildDescriptionWithMigrationBlocks(),
            "26.3");

        Assert.Equal(2, sections.Count);
        Assert.Equal("26.2", sections[0].FromVersion);
        Assert.Equal("26.3", sections[0].ToVersion);
        Assert.Contains("Removed the legacy task API", sections[0].Body);
        Assert.Equal("26.1", sections[1].FromVersion);
        Assert.Contains("Older breaking change", sections[1].Body);
    }

    [Fact]
    public void Extract_returns_empty_when_no_matching_target_version()
    {
        var sections = OpenApiMigrationChangelogExtractor.Extract(
            BuildDescriptionWithMigrationBlocks(),
            "26.2");

        Assert.Empty(sections);
    }

    [Fact]
    public void Extract_returns_empty_when_description_missing()
    {
        Assert.Empty(OpenApiMigrationChangelogExtractor.Extract(null, "26.3"));
        Assert.Empty(OpenApiMigrationChangelogExtractor.Extract(string.Empty, "26.3"));
    }

    [Fact]
    public async Task Extract_reads_migration_section_from_vesta_spec()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "vesta-26.3-migration-snippet.json");
        var document = await OpenApiDocument.FromFileAsync(path);

        var sections = OpenApiMigrationChangelogExtractor.Extract(document.Info.Description, "26.3");

        Assert.Single(sections);
        Assert.Equal("26.2", sections[0].FromVersion);
        Assert.Contains("Made `ClosingDate` read-only", sections[0].Body);
        Assert.DoesNotContain("<details>", sections[0].Body);
    }

    private static string BuildDescriptionWithMigrationBlocks()
        => """
           ## Getting started

           <details>
           <summary><b>Migrating from 26.2 to 26.3</b></summary>

           ### Breaking changes

           - Removed the legacy task API in favor of objectives and objective tasks

           </details>

           <details>
           <summary><b>Migrating from 26.1 to 26.3</b></summary>

           - Older breaking change

           </details>
           """;
}

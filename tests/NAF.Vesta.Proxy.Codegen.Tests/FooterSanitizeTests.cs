using System.Text.RegularExpressions;
using NAF.Vesta.Proxy.Codegen.Commands.Generate;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class FooterSanitizeTests
{
    private static readonly Regex FooterPragmaRegex = new(
        @"#pragma warning restore\s+\d+",
        RegexOptions.Compiled);

    [Fact]
    public void Footer_regex_matches_nswag_restore_line()
    {
        Assert.Matches(FooterPragmaRegex, "#pragma warning restore  108");
    }

    [Fact]
    public void Sanitize_removes_nswag_footer_block()
    {
        var method = typeof(GenerateCommand).GetMethod(
            "SanitizeGeneratedContent",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        Assert.NotNull(method);

        var input = """
            namespace Demo;

            class Foo
            {
            }

            }

            #pragma warning restore  108
            #pragma warning restore  114
            """;

        var result = Assert.IsType<string>(method.Invoke(null, [input]));

        Assert.DoesNotContain("#pragma warning restore", result);
        Assert.DoesNotContain("\n}\n", result.TrimEnd());
        Assert.EndsWith("}", result.TrimEnd());
    }
}

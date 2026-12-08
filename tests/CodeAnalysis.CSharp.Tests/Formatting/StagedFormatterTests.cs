using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

/// <summary>Engine-level regressions that a literal Verify fixture cannot express.</summary>
public class StagedFormatterTests
{
    [Test]
    public async Task Very_long_binary_pattern_formats_without_stack_overflow()
    {
        string source =
            "class C { bool M(int x) => x is "
            + string.Join(" or ", Enumerable.Range(0, 5_000))
            + "; }";

        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

        List<TextChange> changes =
            StagedFormatter.Format(
                tree.GetRoot(),
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        string actual =
            SourceText.From(source)
                .WithChanges(changes)
                .ToString();

        await Assert.That(actual)
            .EndsWith("            or 4999;\n}");
    }

    [Test]
    public async Task Filtered_analysis_preserves_diagnostic_when_compile_error_keeps_line_overwidth()
    {
        const string Source =
            """
            class C
            {
                static int F(int a, int b) => a + b;
                static int M() => F(12345, unknown         +   1);
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        int filterStart = Source.IndexOf("12345", System.StringComparison.Ordinal);
        TextSpan filterSpan = new(filterStart, "12345".Length);

        List<(SyntaxNode Owner, TextSpan ReportedSpan)> reported =
            StagedFormatter.Analyze(
                tree.GetRoot(),
                new FormattingOptions(48, IndentStyle.Space, 4, EndOfLine.Lf),
                TestSemanticModels.Create(tree),
                CancellationToken.None,
                filterSpan
            );

        await Assert.That(reported.Count).IsEqualTo(1);
    }
}

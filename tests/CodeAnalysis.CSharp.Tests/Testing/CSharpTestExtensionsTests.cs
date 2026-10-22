using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

[Skip("All current test classes are temporarily skipped.")]
public sealed class DiagnosticTestExtensionsTests
{
    [Test]
    public async Task Analyzer_test_can_override_formatting_options()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = new();

        test.WithMaxLineLength(120)
            .WithIndentStyle("tab")
            .WithIndentSize(2);

        (string fileName, SourceText content) = test.TestState.AnalyzerConfigFiles.Single();

        await Assert.That(fileName).IsEqualTo("/0/.editorconfig");
        await Assert
            .That(content.ToString().ReplaceLineEndings("\n"))
            .IsEqualTo(
                """
                root = true
                [*.cs]
                max_line_length = 120
                indent_style = tab
                indent_size = 2
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task Code_fix_test_updates_existing_formatting_option()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, EmptyCodeFixProvider, DefaultVerifier> test = new();

        test.WithIndentSize(2)
            .WithIndentSize(8);

        (string fileName, SourceText content) = test.TestState.AnalyzerConfigFiles.Single();

        await Assert.That(fileName).IsEqualTo("/0/.editorconfig");
        await Assert
            .That(content.ToString().ReplaceLineEndings("\n"))
            .IsEqualTo(
                """
                root = true
                [*.cs]
                indent_size = 8
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task Analyzer_test_can_override_end_of_line_with_lf()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = new();

        test.WithEndOfLine("lf");

        (string fileName, SourceText content) = test.TestState.AnalyzerConfigFiles.Single();

        await Assert.That(fileName).IsEqualTo("/0/.editorconfig");
        await Assert
            .That(content.ToString().ReplaceLineEndings("\n"))
            .IsEqualTo(
                """
                root = true
                [*.cs]
                end_of_line = lf
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task Code_fix_test_can_override_end_of_line_with_crlf()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, EmptyCodeFixProvider, DefaultVerifier> test = new();

        test.WithEndOfLine("crlf");

        (string fileName, SourceText content) = test.TestState.AnalyzerConfigFiles.Single();

        await Assert.That(fileName).IsEqualTo("/0/.editorconfig");
        await Assert
            .That(content.ToString().ReplaceLineEndings("\n"))
            .IsEqualTo(
                """
                root = true
                [*.cs]
                end_of_line = crlf
                """.ReplaceLineEndings("\n")
            );
    }

}

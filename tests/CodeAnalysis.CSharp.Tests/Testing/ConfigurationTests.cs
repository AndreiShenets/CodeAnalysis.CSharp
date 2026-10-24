using System;
using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

// Infrastructure probes: validate configuration plumbing, not syntax-kind coverage.
public sealed class ConfigurationTests
{
    [Test]
    public void Effective_defaults_match_omitted_metadata_settings()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();
        TestAreaAttribute area = CreateArea(AssertionKind.NoDiagnostic);

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        area.ValidateAgainst(
            actual,
            AssertionKind.NoDiagnostic,
            nameof(Effective_defaults_match_omitted_metadata_settings)
        );
    }

    [Test]
    public async Task Analyzer_overrides_and_lf_match_generated_configuration_and_metadata()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(80)
                .WithIndentStyle("tab")
                .WithIndentSize(2)
                .WithEndOfLine("lf");

        TestAreaAttribute area = CreateArea(AssertionKind.NoDiagnostic);
        area.MaxLineLength = 80;
        area.IndentStyle = Indentation.Tab;
        area.IndentSize = 2;
        area.EndOfLine = LineEnding.Lf;

        (string fileName, SourceText content) = test.TestState.AnalyzerConfigFiles.Single();

        await Assert.That(fileName).IsEqualTo("/0/.editorconfig");

        await Assert.That(content.ToString().ReplaceLineEndings("\n"))
            .IsEqualTo(
                """
                root = true
                [*.cs]
                max_line_length = 80
                indent_style = tab
                indent_size = 2
                end_of_line = lf
                """.ReplaceLineEndings("\n")
            );

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        area.ValidateAgainst(
            actual,
            AssertionKind.NoDiagnostic,
            nameof(Analyzer_overrides_and_lf_match_generated_configuration_and_metadata)
        );
    }

    [Test]
    public async Task Fixer_updates_and_crlf_match_generated_configuration_and_metadata()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithIndentSize(2)
                .WithIndentSize(8)
                .WithEndOfLine("crlf")
                .WithPreprocessorSymbols("FIRST");

        TestAreaAttribute area = CreateArea(AssertionKind.Fix);
        area.IndentSize = 8;
        area.EndOfLine = LineEnding.CrLf;

        (string fileName, SourceText content) = test.TestState.AnalyzerConfigFiles.Single();

        await Assert.That(fileName).IsEqualTo("/0/.editorconfig");

        await Assert.That(content.ToString().ReplaceLineEndings("\n"))
            .IsEqualTo(
                """
                root = true
                [*.cs]
                indent_size = 8
                end_of_line = crlf
                """.ReplaceLineEndings("\n")
            );

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        area.ValidateAgainst(
            actual,
            AssertionKind.Fix,
            nameof(Fixer_updates_and_crlf_match_generated_configuration_and_metadata)
        );
    }

    [Test]
    public async Task Unsupported_configuration_scope_is_reported_explicitly()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                """
                root = true
                [Special.cs]
                indent_size = 2
                """
            )
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("[Special.cs]");
    }

    [Test]
    public async Task Unsupported_multiple_projects_are_reported_explicitly()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.TestState.AdditionalProjects["Other"].Sources.Add(
            """
            class Other { }
            """
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("multiple projects");
    }

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below
    )]
    public async Task Analyzer_verification_reports_the_test_and_mismatched_setting()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => StructuralHonestyAnalyzer.CreateTest()
                    .WithMaxLineLength(80)
                    .VerifyAsync(
                        """
                        class C { }
                        """
                    )
            );

        await Assert.That(exception!.Message).Contains(nameof(Analyzer_verification_reports_the_test_and_mismatched_setting));
        await Assert.That(exception!.Message).Contains(nameof(TestAreaAttribute.MaxLineLength));
    }

    [Test]
    public async Task Fixer_verification_reports_missing_metadata()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
                    """
                    class C { }
                    """,
                    """
                    class C { }
                    """
                )
            );

        await Assert.That(exception!.Message).Contains(nameof(Fixer_verification_reports_missing_metadata));
        await Assert.That(exception!.Message).Contains("TestArea");
        await Assert.That(exception!.Message.ToLowerInvariant()).Contains("missing");
    }

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Diagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below
    )]
    public async Task Analyzer_verification_reports_an_assertion_kind_mismatch()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => StructuralHonestyAnalyzer.VerifyAsync(
                    """
                    class C { }
                    """
                )
            );

        await Assert.That(exception!.Message).Contains(nameof(Analyzer_verification_reports_an_assertion_kind_mismatch));
        await Assert.That(exception!.Message).Contains(nameof(AssertionKind.Diagnostic));
        await Assert.That(exception!.Message).Contains(nameof(AssertionKind.NoDiagnostic));
    }

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public async Task Direct_operation_validation_reports_a_settings_mismatch()
    {
        FormattingOptions options = new(80, IndentStyle.Space, 4, null);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation)
            );

        await Assert.That(exception.Message).Contains(nameof(Direct_operation_validation_reports_a_settings_mismatch));
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.MaxLineLength));
    }

    private static TestAreaAttribute CreateArea(AssertionKind assertion) =>
        new(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            assertion,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below
        );
}

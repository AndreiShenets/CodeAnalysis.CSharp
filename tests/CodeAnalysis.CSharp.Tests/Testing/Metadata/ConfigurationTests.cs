using System;
using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

// #257: test-review proposal; dependent validation remains unimplemented until human review.
// Eventual discovery must exclude this exact infrastructure class, not all Testing tests.
// Its negative integration cases deliberately omit metadata or declare incompatible metadata.
public sealed class ConfigurationTests
{
    [Test]
    public async Task Effective_options_use_real_analyzer_builder_defaults()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        await Assert.That(actual.MaxLineLength).IsEqualTo(120u);
        await Assert.That(actual.IndentStyle).IsEqualTo(IndentStyle.Space);
        await Assert.That(actual.IndentSize).IsEqualTo(4u);
        await Assert.That(actual.LineEnding).IsNull();
    }

    [Test]
    public async Task Effective_options_read_all_four_analyzer_builder_overrides()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(80)
                .WithIndentStyle("tab")
                .WithIndentSize(2)
                .WithEndOfLine("crlf");

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        await Assert.That(actual.MaxLineLength).IsEqualTo(80u);
        await Assert.That(actual.IndentStyle).IsEqualTo(IndentStyle.Tab);
        await Assert.That(actual.IndentSize).IsEqualTo(2u);
        await Assert.That(actual.LineEnding).IsEqualTo("crlf");
    }

    [Test]
    public async Task Effective_options_use_final_code_fix_builder_value()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithIndentSize(2)
                .WithIndentSize(8);

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        await Assert.That(actual.MaxLineLength).IsEqualTo(120u);
        await Assert.That(actual.IndentStyle).IsEqualTo(IndentStyle.Space);
        await Assert.That(actual.IndentSize).IsEqualTo(8u);
        await Assert.That(actual.LineEnding).IsNull();
    }

    [Test]
    public async Task Effective_options_trim_values_and_ignore_named_value_case()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                """
                root = true
                [*.cs]
                max_line_length =   80
                indent_style =   TaB
                indent_size =   2
                end_of_line =   CrLf
                """
            )
        );

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        await Assert.That(actual.MaxLineLength).IsEqualTo(80u);
        await Assert.That(actual.IndentStyle).IsEqualTo(IndentStyle.Tab);
        await Assert.That(actual.IndentSize).IsEqualTo(2u);
        await Assert.That(actual.LineEnding).IsEqualTo("crlf");
    }

    [Test]
    public async Task Effective_options_preserve_binder_fallbacks_for_invalid_values()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                """
                root = true
                [*.cs]
                max_line_length = 0
                indent_style = invalid
                indent_size = 4294967296
                end_of_line = unset
                """
            )
        );

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        await Assert.That(actual.MaxLineLength).IsEqualTo(120u);
        await Assert.That(actual.IndentStyle).IsEqualTo(IndentStyle.Space);
        await Assert.That(actual.IndentSize).IsEqualTo(4u);
        await Assert.That(actual.LineEnding).IsNull();
    }

    [Test]
    public async Task Effective_options_reject_unsupported_config_path()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/nested/.editorconfig",
                """
                root = true
                [*.cs]
                indent_size = 2
                """
            )
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("/0/nested/.editorconfig");
    }

    [Test]
    public async Task Effective_options_reject_unsupported_section_scope()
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
    public async Task Effective_options_reject_multiple_config_files_instead_of_choosing_one()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithIndentSize(2);

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/nested/.editorconfig",
                """
                [*.cs]
                indent_size = 8
                """
            )
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("AnalyzerConfigFiles");
        await Assert.That(exception.Message.ToLowerInvariant()).Contains("multiple");
    }

    [Test]
    public async Task Effective_options_reject_configuration_changing_solution_transforms()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithIndentSize(2);

        // Reject an unsupported configuration mutation explicitly rather than reporting
        // the stale TestState value. Ordinary parse/compilation transforms remain supported.
        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithAnalyzerConfigDocumentText(
                    solution.GetProject(projectId)!.AnalyzerConfigDocuments.Single().Id,
                    SourceText.From(
                        """
                        root = true
                        [*.cs]
                        indent_size = 8
                        """
                    )
                )
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("SolutionTransforms");
    }

    [Test]
    public async Task Effective_options_support_existing_preprocessor_helper()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithIndentSize(2)
                .WithPreprocessorSymbols("FIRST");

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        await Assert.That(actual.IndentSize).IsEqualTo(2u);
        await Assert.That(actual.MaxLineLength).IsEqualTo(120u);
    }

    [Test]
    public async Task Effective_options_apply_builder_settings_to_a_named_CSharp_source()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(80);

        test.TestState.Sources.Add(
            (
                "/0/Named.cs",
                """
                class C { }
                """
            )
        );

        FormattingOptions actual = FormatterTestMetadata.GetEffectiveOptions(test);

        await Assert.That(actual.MaxLineLength).IsEqualTo(80u);
    }

    [Test]
    public async Task Effective_options_reject_source_outside_supported_configuration_scope()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(80);

        test.TestState.Sources.Add(
            (
                "/outside/Named.cs",
                """
                class C { }
                """
            )
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("/outside/Named.cs");
    }

    [Test]
    public async Task Effective_options_reject_source_not_matched_by_CSharp_section()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(80);

        test.TestState.Sources.Add(
            (
                "/0/Source.txt",
                """
                class C { }
                """
            )
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("/0/Source.txt");
    }

    [Test]
    public async Task Effective_options_reject_fixed_state_config_override()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithIndentSize(2);

        test.FixedState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                """
                root = true
                [*.cs]
                indent_size = 8
                """
            )
        );

        NotSupportedException exception =
            Assert.Throws<NotSupportedException>(() => FormatterTestMetadata.GetEffectiveOptions(test));

        await Assert.That(exception.Message).Contains("FixedState");
        await Assert.That(exception.Message).Contains("AnalyzerConfigFiles");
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
    public Task No_diagnostic_static_verification_accepts_matching_metadata() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C { }
            """
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        IndentSize = 2
    )]
    public Task Fix_builder_verification_accepts_matching_effective_settings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(2)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                where T : class
                { }↑
                """,
                """
                class C<T>
                  where T : class
                { }
                """
            );

    [Test]
    public async Task Fix_static_verification_rejects_missing_metadata_and_names_current_test()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () =>
                    T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
                        """
                        ↓class C<T>
                        where T : class
                        { }↑
                        """,
                        """
                        class C<T>
                            where T : class
                        { }
                        """
                    )
            );

        await Assert
            .That(exception!.Message)
            .Contains(nameof(Fix_static_verification_rejects_missing_metadata_and_names_current_test));

        await Assert.That(exception!.Message).Contains("TestArea");
        await Assert.That(exception!.Message.ToLowerInvariant()).Contains("missing");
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
    public async Task No_diagnostic_builder_verification_rejects_wrong_settings_and_names_dimension()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () =>
                    StructuralHonestyAnalyzer.CreateTest()
                        .WithMaxLineLength(80)
                        .VerifyAsync(
                            """
                            class C { }
                            """
                        )
            );

        await Assert
            .That(exception!.Message)
            .Contains(nameof(No_diagnostic_builder_verification_rejects_wrong_settings_and_names_dimension));

        await Assert.That(exception!.Message).Contains(nameof(TestAreaAttribute.MaxLineLength));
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
    public async Task No_diagnostic_builder_verification_rejects_assertion_kind_mismatch()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () =>
                    StructuralHonestyAnalyzer.CreateTest()
                        .VerifyAsync(
                            """
                            class C { }
                            """
                        )
            );

        await Assert
            .That(exception!.Message)
            .Contains(nameof(No_diagnostic_builder_verification_rejects_assertion_kind_mismatch));

        await Assert.That(exception!.Message.ToLowerInvariant()).Contains("assertion");
        await Assert.That(exception!.Message).Contains(nameof(AssertionKind.Diagnostic));
        await Assert.That(exception!.Message).Contains(nameof(AssertionKind.NoDiagnostic));
    }

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        IndentStyle = Indentation.Tab
    )]
    public async Task No_diagnostic_static_analyzer_verification_rejects_settings_mismatch()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => StructuralHonestyAnalyzer.VerifyAsync(
                    """
                    class C { }
                    """
                )
            );

        await Assert.That(exception!.Message)
            .Contains(nameof(No_diagnostic_static_analyzer_verification_rejects_settings_mismatch));

        await Assert.That(exception!.Message).Contains(nameof(TestAreaAttribute.IndentStyle));
    }

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below
    )]
    public async Task No_diagnostic_fixer_builder_verification_rejects_settings_mismatch()
    {
        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                    .WithMaxLineLength(80)
                    .VerifyAsync(
                        """
                        class C { }
                        """,
                        """
                        class C { }
                        """
                    )
            );

        await Assert.That(exception!.Message)
            .Contains(nameof(No_diagnostic_fixer_builder_verification_rejects_settings_mismatch));

        await Assert.That(exception!.Message).Contains(nameof(TestAreaAttribute.MaxLineLength));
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
    public async Task No_diagnostic_direct_RunAsync_rejects_settings_mismatch()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(80);

        test.TestState.Sources.Add(
            (
                "/0/Named.cs",
                """
                class C { }
                """
            )
        );

        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() => test.RunAsync());

        await Assert.That(exception!.Message).Contains(nameof(No_diagnostic_direct_RunAsync_rejects_settings_mismatch));
        await Assert.That(exception!.Message).Contains(nameof(TestAreaAttribute.MaxLineLength));
    }

    [Test]
    public async Task Direct_operation_validation_rejects_missing_metadata()
    {
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation)
            );

        await Assert.That(exception.Message).Contains(nameof(Direct_operation_validation_rejects_missing_metadata));
        await Assert.That(exception.Message).Contains("TestArea");
        await Assert.That(exception.Message.ToLowerInvariant()).Contains("missing");
    }

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public async Task Direct_operation_validation_rejects_settings_mismatch()
    {
        FormattingOptions options = new(80, IndentStyle.Space, 4, null);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation)
            );

        await Assert.That(exception.Message).Contains(nameof(Direct_operation_validation_rejects_settings_mismatch));
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.MaxLineLength));
    }
}

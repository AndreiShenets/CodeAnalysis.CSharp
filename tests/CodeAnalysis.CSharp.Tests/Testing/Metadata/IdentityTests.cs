using System;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

// Intended behavior for issue #257 review. Behavioral calls remain intentionally red until approved.
public sealed class IdentityTests
{
    [Test]
    public async Task NoAction_is_valid_for_an_unchanged_case()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsTrue();
    }

    [Test]
    public async Task Non_syntax_subject_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(string),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Undefined_optional_item_count_is_invalid()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.Items = (ItemCount)999;

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Zero_width_is_invalid()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.MaxLineLength = 0;

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Omitted_optional_dimensions_use_shared_settings_defaults()
    {
        TestAreaAttribute area = CreateUnchangedArea();

        await Assert.That(area.Items).IsEqualTo(ItemCount.Unspecified);
        await Assert.That(area.MaxLineLength).IsEqualTo(FormattingOptions.DefaultMaxLineLength);
        await Assert.That(area.IndentStyle).IsEqualTo((Indentation)FormattingOptions.DefaultIndentStyle);
        await Assert.That(area.IndentSize).IsEqualTo(FormattingOptions.DefaultIndentSize);
        await Assert.That(area.EndOfLine).IsEqualTo(LineEnding.Infer);
        await Assert.That(area.Trivia).IsEqualTo(TriviaKind.None);
        await Assert.That(area.Gaps).IsEqualTo(Gap.Unspecified);
        await Assert.That(area.ExplicitUniqueAttribute).IsNull();
        await Assert.That(area.InputEndOfLine).IsEqualTo(InputLineEnding.Unspecified);
        await Assert.That(area.FinalNewline).IsEqualTo(FinalNewline.Unspecified);
        await Assert.That(area.Branch).IsEqualTo(ConditionalBranch.Unspecified);
        await Assert.That(area.Settings).IsEqualTo(SettingsInput.Default);
    }

    [Test]
    public async Task Explicit_and_omitted_defaults_have_equal_identity()
    {
        TestAreaAttribute omitted = CreateUnchangedArea();

        TestAreaAttribute explicitDefaults =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            )
            {
                Items = ItemCount.Unspecified,
                MaxLineLength = FormattingOptions.DefaultMaxLineLength,
                IndentStyle = (Indentation)FormattingOptions.DefaultIndentStyle,
                IndentSize = FormattingOptions.DefaultIndentSize,
                EndOfLine = LineEnding.Infer,
                Trivia = TriviaKind.None,
                Gaps = Gap.Unspecified,
                ExplicitUniqueAttribute = null,
                InputEndOfLine = InputLineEnding.Unspecified,
                FinalNewline = FinalNewline.Unspecified,
                Branch = ConditionalBranch.Unspecified,
                Settings = SettingsInput.Default
            };

        await Assert.That(omitted.GetIdentity()).IsEqualTo(explicitDefaults.GetIdentity());
    }

    [Test]
    public async Task Optional_item_count_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();
        TestAreaAttribute changed = CreateUnchangedArea();
        changed.Items = ItemCount.Multiple;

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Max_line_length_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();
        baseline.MaxLineLength = 80;
        TestAreaAttribute changed = CreateUnchangedArea();
        changed.MaxLineLength = 81;

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Different_subjects_in_the_same_host_have_different_identity()
    {
        TestAreaAttribute usingDirective =
            CreateUnchangedArea(typeof(UsingDirectiveSyntax), typeof(CompilationUnitSyntax));

        TestAreaAttribute externAlias =
            CreateUnchangedArea(typeof(ExternAliasDirectiveSyntax), typeof(CompilationUnitSyntax));

        await Assert.That(usingDirective.IsValid()).IsTrue();
        await Assert.That(externAlias.IsValid()).IsTrue();
        await Assert.That(usingDirective.GetIdentity()).IsNotEqualTo(externAlias.GetIdentity());
    }

    [Test]
    public async Task The_same_subject_in_different_hosts_has_different_identity()
    {
        TestAreaAttribute rootUsing =
            CreateUnchangedArea(typeof(UsingDirectiveSyntax), typeof(CompilationUnitSyntax));

        TestAreaAttribute namespaceUsing =
            CreateUnchangedArea(typeof(UsingDirectiveSyntax), typeof(NamespaceDeclarationSyntax));

        await Assert.That(rootUsing.IsValid()).IsTrue();
        await Assert.That(namespaceUsing.IsValid()).IsTrue();
        await Assert.That(rootUsing.GetIdentity()).IsNotEqualTo(namespaceUsing.GetIdentity());
    }

    [Test]
    public Task Trivia_roles_change_identity() =>
        AssertDimensionChangesIdentity(area => area.Trivia = TriviaKind.Directive | TriviaKind.DisabledText);

    [Test]
    public Task Gap_shape_changes_identity() =>
        AssertDimensionChangesIdentity(area => area.Gaps = Gap.WhitespaceOnlyLines);

    [Test]
    public Task Explicit_unique_attribute_changes_identity() =>
        // Generated-code recognition is a distinct variant of an otherwise identical formatting area.
        AssertDimensionChangesIdentity(area => area.ExplicitUniqueAttribute = "Generated header");

    [Test]
    public async Task Different_explicit_unique_attributes_have_different_identity()
    {
        TestAreaAttribute header = CreateUnchangedArea();
        // These are distinct generated-code recognition mechanisms with the same formatting area.
        header.ExplicitUniqueAttribute = "Generated header";
        TestAreaAttribute fileName = CreateUnchangedArea();
        // Filename-based generated-code detection is independent of a generated header.
        fileName.ExplicitUniqueAttribute = "Generated filename";

        await Assert.That(header.GetIdentity()).IsNotEqualTo(fileName.GetIdentity());
    }

    [Test]
    public async Task Omitted_and_explicit_null_unique_attributes_have_equal_identity()
    {
        TestAreaAttribute omitted = CreateUnchangedArea();
        TestAreaAttribute explicitNull = CreateUnchangedArea();
        explicitNull.ExplicitUniqueAttribute = null;

        await Assert.That(omitted.GetIdentity()).IsEqualTo(explicitNull.GetIdentity());
    }

    [Test]
    public Task Input_line_ending_changes_identity() =>
        AssertDimensionChangesIdentity(area => area.InputEndOfLine = InputLineEnding.Mixed);

    [Test]
    public async Task Line_ending_mismatch_trigger_is_valid_and_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();

        TestAreaAttribute mismatch =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.LineEndingMismatch,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(mismatch.IsValid()).IsTrue();
        await Assert.That(mismatch.GetIdentity()).IsNotEqualTo(baseline.GetIdentity());
    }

    [Test]
    public Task Final_newline_presence_changes_identity() =>
        AssertDimensionChangesIdentity(area => area.FinalNewline = FinalNewline.Present);

    [Test]
    public Task Active_conditional_branch_changes_identity() =>
        AssertDimensionChangesIdentity(area => area.Branch = ConditionalBranch.Alternative);

    [Test]
    public Task Invalid_settings_input_changes_identity_without_changing_effective_defaults() =>
        AssertDimensionChangesIdentity(area => area.Settings = SettingsInput.InvalidEndOfLine);

    [Test]
    public Task Undefined_trivia_flag_is_invalid() =>
        AssertInvalidDimension(area => area.Trivia = (TriviaKind)128);

    [Test]
    public Task Undefined_gap_shape_is_invalid() =>
        AssertInvalidDimension(area => area.Gaps = (Gap)999);

    [Test]
    public Task Undefined_input_line_ending_is_invalid() =>
        AssertInvalidDimension(area => area.InputEndOfLine = (InputLineEnding)999);

    [Test]
    public Task Undefined_final_newline_presence_is_invalid() =>
        AssertInvalidDimension(area => area.FinalNewline = (FinalNewline)999);

    [Test]
    public Task Undefined_conditional_branch_is_invalid() =>
        AssertInvalidDimension(area => area.Branch = (ConditionalBranch)999);

    [Test]
    public Task Undefined_settings_input_is_invalid() =>
        AssertInvalidDimension(area => area.Settings = (SettingsInput)999);

    [Test]
    public async Task Explicit_unique_attribute_does_not_bypass_effective_settings_validation()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        // A justified variant must not exempt the case from effective-settings comparison.
        area.ExplicitUniqueAttribute = "Generated header";

        FormattingOptions actual = new(80, IndentStyle.Space, 4, EndOfLine.Infer);

        await Assert.That(() => area.ValidateAgainst(actual, AssertionKind.NoDiagnostic, "ExplicitUniqueAttribute"))
            .Throws<InvalidOperationException>();
    }

    private static async Task AssertDimensionChangesIdentity(Action<TestAreaAttribute> change)
    {
        TestAreaAttribute baseline = CreateUnchangedArea();
        TestAreaAttribute changed = CreateUnchangedArea();
        change(changed);

        await Assert.That(changed.IsValid()).IsTrue();
        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    private static async Task AssertInvalidDimension(Action<TestAreaAttribute> change)
    {
        TestAreaAttribute area = CreateUnchangedArea();
        change(area);

        await Assert.That(area.IsValid()).IsFalse();
        await Assert.That(() => area.GetIdentity()).Throws<InvalidOperationException>();
    }

    private static TestAreaAttribute CreateUnchangedArea(Type? subject = null, Type? host = null) =>
        new(
            subject ?? typeof(ParameterListSyntax),
            host ?? typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        );
}

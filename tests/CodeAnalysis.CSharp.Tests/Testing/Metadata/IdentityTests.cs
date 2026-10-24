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
    public async Task Diagnostic_is_a_valid_assertion_kind()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.Diagnostic,
                Trigger.Multiline,
                Layout.Multiline,
                ExpectedAction.Normalize,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsTrue();
    }

    [Test]
    public async Task DirectOperation_is_a_valid_assertion_kind()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.DirectOperation,
                Trigger.OverWidth,
                Layout.SingleLine,
                ExpectedAction.Expand,
                WidthPosition.Above
            );

        await Assert.That(area.IsValid()).IsTrue();
    }

    [Test]
    public async Task Unspecified_assertion_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.Unspecified,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Unspecified_trigger_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.Unspecified,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Unspecified_initial_layout_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.Unspecified,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Unspecified_action_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.Unspecified,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Unspecified_width_position_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.Unspecified
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Undefined_assertion_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                (AssertionKind)999,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Undefined_trigger_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                (Trigger)999,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Undefined_initial_layout_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                (Layout)999,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Undefined_action_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                (ExpectedAction)999,
                WidthPosition.NotRelevant
            );

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Undefined_width_position_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                (WidthPosition)999
            );

        await Assert.That(area.IsValid()).IsFalse();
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
    public async Task Non_syntax_host_is_invalid()
    {
        TestAreaAttribute area =
            new(
                typeof(ParameterListSyntax),
                typeof(object),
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
    public async Task Undefined_optional_indentation_is_invalid()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.IndentStyle = (Indentation)999;

        await Assert.That(area.IsValid()).IsFalse();
    }

    [Test]
    public async Task Undefined_optional_line_ending_is_invalid()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.EndOfLine = (LineEnding)999;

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
    public async Task Zero_indent_size_is_invalid()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.IndentSize = 0;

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
                EndOfLine = LineEnding.Infer
            };

        await Assert.That(omitted.GetIdentity()).IsEqualTo(explicitDefaults.GetIdentity());
    }

    [Test]
    public async Task Separate_instances_have_value_equal_identity()
    {
        TestAreaAttribute first = CreateUnchangedArea();
        TestAreaAttribute second = CreateUnchangedArea();

        object firstIdentity = first.GetIdentity();
        object secondIdentity = second.GetIdentity();

        await Assert.That(firstIdentity).IsEqualTo(secondIdentity);
        await Assert.That(firstIdentity.GetHashCode()).IsEqualTo(secondIdentity.GetHashCode());
    }

    [Test]
    public async Task Subject_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();

        TestAreaAttribute changed =
            new(
                typeof(ArgumentListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Host_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();

        TestAreaAttribute changed =
            new(
                typeof(ParameterListSyntax),
                typeof(ConstructorDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Assertion_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();

        TestAreaAttribute changed =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.DirectOperation,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Trigger_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();

        TestAreaAttribute changed =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.ChildExpansion,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Initial_layout_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();

        TestAreaAttribute changed =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.Multiline,
                ExpectedAction.NoAction,
                WidthPosition.NotRelevant
            );

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Action_changes_identity()
    {
        TestAreaAttribute baseline =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.Fix,
                Trigger.Multiline,
                Layout.Multiline,
                ExpectedAction.Normalize,
                WidthPosition.NotRelevant
            );

        TestAreaAttribute changed =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.Fix,
                Trigger.Multiline,
                Layout.Multiline,
                ExpectedAction.Expand,
                WidthPosition.NotRelevant
            );

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Width_position_changes_identity()
    {
        TestAreaAttribute baseline =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.Below
            );

        TestAreaAttribute changed =
            new(
                typeof(ParameterListSyntax),
                typeof(MethodDeclarationSyntax),
                AssertionKind.NoDiagnostic,
                Trigger.None,
                Layout.SingleLine,
                ExpectedAction.NoAction,
                WidthPosition.At
            );

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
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
    public async Task Indentation_style_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();
        baseline.IndentStyle = Indentation.Space;
        TestAreaAttribute changed = CreateUnchangedArea();
        changed.IndentStyle = Indentation.Tab;

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Indentation_size_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();
        baseline.IndentSize = 2;
        TestAreaAttribute changed = CreateUnchangedArea();
        changed.IndentSize = 3;

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Line_ending_changes_identity()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();
        baseline.EndOfLine = LineEnding.Lf;
        TestAreaAttribute changed = CreateUnchangedArea();
        changed.EndOfLine = LineEnding.CrLf;

        await Assert.That(baseline.GetIdentity()).IsNotEqualTo(changed.GetIdentity());
    }

    [Test]
    public async Task Width_accepts_uint_maximum_without_truncating_identity()
    {
        TestAreaAttribute maximum = CreateUnchangedArea();
        maximum.MaxLineLength = uint.MaxValue;
        TestAreaAttribute adjacent = CreateUnchangedArea();
        adjacent.MaxLineLength = 4_294_967_294;

        await Assert.That(maximum.IsValid()).IsTrue();
        await Assert.That(maximum.MaxLineLength).IsEqualTo(uint.MaxValue);
        await Assert.That(maximum.GetIdentity()).IsNotEqualTo(adjacent.GetIdentity());
    }

    [Test]
    public async Task Indent_size_accepts_uint_maximum_without_truncating_identity()
    {
        TestAreaAttribute maximum = CreateUnchangedArea();
        maximum.IndentSize = uint.MaxValue;
        TestAreaAttribute adjacent = CreateUnchangedArea();
        adjacent.IndentSize = 4_294_967_294;

        await Assert.That(maximum.IsValid()).IsTrue();
        await Assert.That(maximum.IndentSize).IsEqualTo(uint.MaxValue);
        await Assert.That(maximum.GetIdentity()).IsNotEqualTo(adjacent.GetIdentity());
    }

    [Test]
    public async Task Smallest_positive_width_and_indent_size_are_valid()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.MaxLineLength = 1;
        area.IndentSize = 1;

        await Assert.That(area.IsValid()).IsTrue();
    }

    [Test]
    public void Matching_shared_defaults_are_accepted()
    {
        TestAreaAttribute area = CreateUnchangedArea();

        FormattingOptions actual =
            new(
                FormattingOptions.DefaultMaxLineLength,
                FormattingOptions.DefaultIndentStyle,
                FormattingOptions.DefaultIndentSize,
                null
            );

        area.ValidateAgainst(
            actual,
            AssertionKind.NoDiagnostic,
            nameof(Matching_shared_defaults_are_accepted)
        );
    }

    [Test]
    public void Matching_explicit_settings_are_accepted()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.MaxLineLength = 80;
        area.IndentStyle = Indentation.Tab;
        area.IndentSize = 2;
        area.EndOfLine = LineEnding.CrLf;

        FormattingOptions actual = new(80, IndentStyle.Tab, 2, "crlf");

        area.ValidateAgainst(
            actual,
            AssertionKind.NoDiagnostic,
            nameof(Matching_explicit_settings_are_accepted)
        );
    }

    [Test]
    public void Matching_uint_maximum_settings_are_accepted()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.MaxLineLength = uint.MaxValue;
        area.IndentSize = uint.MaxValue;

        FormattingOptions actual =
            new(
                uint.MaxValue,
                FormattingOptions.DefaultIndentStyle,
                uint.MaxValue,
                null
            );

        area.ValidateAgainst(
            actual,
            AssertionKind.NoDiagnostic,
            nameof(Matching_uint_maximum_settings_are_accepted)
        );
    }

    [Test]
    public async Task Width_mismatch_names_the_test()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.MaxLineLength = 80;

        FormattingOptions actual =
            new(
                81,
                FormattingOptions.DefaultIndentStyle,
                FormattingOptions.DefaultIndentSize,
                null
            );

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => area.ValidateAgainst(actual, AssertionKind.NoDiagnostic, "WidthMismatchProbe")
            );

        await Assert.That(exception.Message).Contains("WidthMismatchProbe");
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.MaxLineLength));
    }

    [Test]
    public async Task Assertion_mismatch_names_the_test()
    {
        TestAreaAttribute area = CreateUnchangedArea();

        FormattingOptions actual =
            new(
                FormattingOptions.DefaultMaxLineLength,
                FormattingOptions.DefaultIndentStyle,
                FormattingOptions.DefaultIndentSize,
                null
            );

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => area.ValidateAgainst(actual, AssertionKind.Fix, "AssertionMismatchProbe")
            );

        await Assert.That(exception.Message).Contains("AssertionMismatchProbe");
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.Assertion));
    }

    [Test]
    public async Task Indentation_style_mismatch_names_the_test()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.IndentStyle = Indentation.Space;

        FormattingOptions actual =
            new(
                FormattingOptions.DefaultMaxLineLength,
                IndentStyle.Tab,
                FormattingOptions.DefaultIndentSize,
                null
            );

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => area.ValidateAgainst(actual, AssertionKind.NoDiagnostic, "IndentationStyleMismatchProbe")
            );

        await Assert.That(exception.Message).Contains("IndentationStyleMismatchProbe");
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.IndentStyle));
    }

    [Test]
    public async Task Indentation_size_mismatch_names_the_test()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.IndentSize = 2;

        FormattingOptions actual =
            new(
                FormattingOptions.DefaultMaxLineLength,
                FormattingOptions.DefaultIndentStyle,
                3,
                null
            );

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => area.ValidateAgainst(actual, AssertionKind.NoDiagnostic, "IndentationSizeMismatchProbe")
            );

        await Assert.That(exception.Message).Contains("IndentationSizeMismatchProbe");
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.IndentSize));
    }

    [Test]
    public async Task Line_ending_mismatch_names_the_test()
    {
        TestAreaAttribute area = CreateUnchangedArea();
        area.EndOfLine = LineEnding.Lf;

        FormattingOptions actual =
            new(
                FormattingOptions.DefaultMaxLineLength,
                FormattingOptions.DefaultIndentStyle,
                FormattingOptions.DefaultIndentSize,
                "crlf"
            );

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => area.ValidateAgainst(actual, AssertionKind.NoDiagnostic, "LineEndingMismatchProbe")
            );

        await Assert.That(exception.Message).Contains("LineEndingMismatchProbe");
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.EndOfLine));
    }

    [Test]
    public async Task Inferred_and_explicit_line_endings_are_not_interchangeable()
    {
        TestAreaAttribute area = CreateUnchangedArea();

        FormattingOptions actual =
            new(
                FormattingOptions.DefaultMaxLineLength,
                FormattingOptions.DefaultIndentStyle,
                FormattingOptions.DefaultIndentSize,
                "lf"
            );

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => area.ValidateAgainst(actual, AssertionKind.NoDiagnostic, "InferredLineEndingMismatchProbe")
            );

        await Assert.That(exception.Message).Contains("InferredLineEndingMismatchProbe");
        await Assert.That(exception.Message).Contains(nameof(TestAreaAttribute.EndOfLine));
    }

    private static TestAreaAttribute CreateUnchangedArea() =>
        new(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        );
}

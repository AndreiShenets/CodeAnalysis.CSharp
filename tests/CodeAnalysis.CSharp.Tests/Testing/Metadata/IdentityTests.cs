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

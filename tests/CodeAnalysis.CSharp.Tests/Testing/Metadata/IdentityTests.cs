using System;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class IdentityTests
{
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

        await Assert.That(omitted.GetIdentity())
            .IsEqualTo(explicitDefaults.GetIdentity());
    }

    [Test]
    public async Task Different_subjects_in_the_same_host_have_different_identity()
    {
        TestAreaAttribute usingDirective =
            CreateUnchangedArea(
                typeof(UsingDirectiveSyntax),
                typeof(CompilationUnitSyntax)
            );

        TestAreaAttribute externAlias =
            CreateUnchangedArea(
                typeof(ExternAliasDirectiveSyntax),
                typeof(CompilationUnitSyntax)
            );

        await Assert.That(usingDirective.GetIdentity())
            .IsNotEqualTo(externAlias.GetIdentity());
    }

    [Test]
    public async Task The_same_subject_in_different_hosts_has_different_identity()
    {
        TestAreaAttribute rootUsing =
            CreateUnchangedArea(
                typeof(UsingDirectiveSyntax),
                typeof(CompilationUnitSyntax)
            );

        TestAreaAttribute namespaceUsing =
            CreateUnchangedArea(
                typeof(UsingDirectiveSyntax),
                typeof(NamespaceDeclarationSyntax)
            );

        await Assert.That(rootUsing.GetIdentity())
            .IsNotEqualTo(namespaceUsing.GetIdentity());
    }

    [Test]
    public async Task Explicit_unique_attributes_distinguish_otherwise_identical_areas()
    {
        TestAreaAttribute baseline = CreateUnchangedArea();
        TestAreaAttribute header = CreateUnchangedArea();
        TestAreaAttribute fileName = CreateUnchangedArea();

        // These are distinct generated-code recognition mechanisms with the same formatting area.
        header.ExplicitUniqueAttribute = "Generated header";
        fileName.ExplicitUniqueAttribute = "Generated filename";

        await Assert.That(header.GetIdentity())
            .IsNotEqualTo(baseline.GetIdentity());

        await Assert.That(header.GetIdentity())
            .IsNotEqualTo(fileName.GetIdentity());
    }

    [Test]
    public async Task Explicit_unique_attribute_does_not_bypass_effective_settings_validation()
    {
        TestAreaAttribute area = CreateUnchangedArea();

        // A justified variant must not exempt the case from effective-settings comparison.
        area.ExplicitUniqueAttribute = "Generated header";

        FormattingOptions actual = new(80, IndentStyle.Space, 4, EndOfLine.Infer);

        await Assert
            .That(() => area.ValidateAgainst(actual, AssertionKind.NoDiagnostic, "ExplicitUniqueAttribute"))
            .Throws<InvalidOperationException>();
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

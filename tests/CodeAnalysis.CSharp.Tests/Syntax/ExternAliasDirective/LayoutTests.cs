using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExternAliasDirective;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ExternAliasDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 32,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_overlong_alias_or_protected_inline_semicolon_spacing()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest().WithMaxLineLength(32);

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference.CreateFromFile(
                    typeof(StructuralHonestyAnalyzer).Assembly.Location,
                    MetadataReferenceProperties.Assembly
                        .WithAliases(["LibraryWithAnIntentionallyLongName"])
                )
            );

        return test.VerifyAsync(
            """
            extern alias LibraryWithAnIntentionallyLongName /* reference */  ;
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(ExternAliasDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_authored_keyword_and_identifier_breaks_are_flat_and_unprotected_semicolon_joins()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference.CreateFromFile(
                    typeof(StructuralHonestyAnalyzer).Assembly.Location,
                    MetadataReferenceProperties.Assembly.WithAliases(["Library"])
                )
            );

        return test.VerifyAsync(
            """
            ↓extern


                    alias

                        Library


                    ;↑
            """,
            """
            extern
                alias
                Library;
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(ExternAliasDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_identifier_and_semicolon_use_continuation_and_directive_baselines()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference.CreateFromFile(
                    typeof(StructuralHonestyAnalyzer).Assembly.Location,
                    MetadataReferenceProperties.Assembly.WithAliases(["Library"])
                )
            );

        return test.VerifyAsync(
            """
            ↓extern // keyword

                    alias /* name */

                        Library // reference

                    /* terminator */ ;↑
            """,
            """
            extern // keyword
                alias /* name */
                Library // reference
            /* terminator */
            ;
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(ExternAliasDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_keywords_name_and_semicolon()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference.CreateFromFile(
                    typeof(StructuralHonestyAnalyzer).Assembly.Location,
                    MetadataReferenceProperties.Assembly.WithAliases(["Library"])
                )
            );

        return test.VerifyAsync(
            """
            ↓extern  	 alias  Library  ;↑
            """,
            """
            extern alias Library;
            """
        );
    }
}

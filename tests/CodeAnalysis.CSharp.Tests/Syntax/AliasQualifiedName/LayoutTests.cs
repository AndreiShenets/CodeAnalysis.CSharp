using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AliasQualifiedName;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AliasQualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_attached_and_already_inline_spaced_separators() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                global::System.Int32 attached;
                global :: System.Int32 spaced;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AliasQualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_separator_boundaries_join_without_separator()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(
                typeof(StructuralHonestyAnalyzer).Assembly.Location,
                MetadataReferenceProperties.Assembly.WithAliases(["Library"])
            )
        );

        return test.VerifyAsync(
            """
            extern alias Library;

            class C
            {
                ↓global
                    ::System↑.Int32 beforeSeparator;
                ↓global::

                    System↑.Int32 afterSeparator;
                ↓global::
                    G<int>↑ genericName;
                ↓Library
                    ::AndreiShenets↑.CodeAnalysis.CSharp.StructuralHonestyAnalyzer externAlias;
            }

            class G<T> { }
            """,
            """
            extern alias Library;

            class C
            {
                global::System.Int32 beforeSeparator;
                global::System.Int32 afterSeparator;
                global::G<int> genericName;
                Library::AndreiShenets.CodeAnalysis.CSharp.StructuralHonestyAnalyzer externAlias;
            }

            class G<T> { }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(AliasQualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_protected_boundaries_place_the_following_part_at_name_line_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓global // alias
            ::System↑.Int32 beforeSeparator;
                ↓global:: // alias

                            System↑.Int32 afterSeparator;
            }
            """,
            """
            class C
            {
                global // alias
                    ::System.Int32 beforeSeparator;
                global:: // alias
                    System.Int32 afterSeparator;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AliasQualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_part_on_multiline_comment_final_line_separates_at_name_line_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓global /* alias
                   exact interior */ ::System↑.Int32 beforeSeparator;
                ↓global:: /* alias
                   exact interior */ System↑.Int32 afterSeparator;
            }
            """,
            """
            class C
            {
                global /* alias
                   exact interior */
                    ::System.Int32 beforeSeparator;
                global:: /* alias
                   exact interior */
                    System.Int32 afterSeparator;
            }
            """
        );
}

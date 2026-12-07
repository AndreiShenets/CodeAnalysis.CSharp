using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParameterList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_short_lists_with_different_counts_and_comment_protected_gaps() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D(  /* first */ int first  /* note */  , int second, int third, int fourth);
            delegate void E(  /* reserved */  );
            delegate void F();
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_short_authored_multiline_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D(
                int first,
                int second
            );
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_partial_chopping_trims_all_owned_gaps_and_joins_whitespace_separated_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                delegate void D↓(

                int first

                    , int second,


                int third

                    )↑;
                """,
                """
                delegate void D(
                    int first,
                    int second,
                    int third
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.BlockComment
                | TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_owned_comment_boundaries_preserves_guarded_commas_and_trailing_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                delegate void D↓(/* opener */
                // first entry
                int first // first

                , int second

                /* separator */ , int third,

                // fourth
                int fourth /* trailing
                 unchanged */

                    // closer
                    )↑;
                """,
                """
                delegate void D(/* opener */
                    // first entry
                    int first // first
                    ,
                    int second
                    /* separator */
                    ,
                    int third,
                    // fourth
                    int fourth /* trailing
                 unchanged */
                    // closer
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_empty_list_indents_comment_inside_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                delegate void D↓(

                    /* reserved */

                    )↑;
                """,
                """
                delegate void D(
                    /* reserved */
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_whitespace_only_empty_list_joins_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ~C↓(


                        )↑ { }
                }
                """,
                """
                class C
                {
                    ~C() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_parameter_chops_list_without_shifting_literal_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                delegate void D↓(string value =
                    @"first

                  interior", int second = 1)↑;
                """,
                """
                delegate void D(
                    string value =
                        @"first

                  interior",
                    int second = 1
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_commas_takes_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M↓(int first,int second,int third)↑ { }
            }
            """,
            """
            class C
            {
                void M(int first, int second, int third) { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_delimiters_and_commas_takes_the_required_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M↓( int first ,  int second	)↑ { }

                void N↓(   )↑ { }
            }
            """,
            """
            class C
            {
                void M(int first, int second) { }

                void N() { }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_short_lists_regardless_of_count_and_inline_spacing() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine(  /* format */ "{0}{1}{2}"  , 1, 2, 3  );
                System.Console.WriteLine(  );
                System.Console.WriteLine(  /* reserved */  );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_authored_multiline_nonempty_and_empty_lists() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine(
                    "{0}",
                    1
                );

                System.Console.WriteLine(
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_partial_chopping_trims_owned_gaps_and_joins_whitespace_separated_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Math.Max↓(

                    System.Math.Min(
                        1,
                        2
                    )

                    ,


                3

                    )↑;
                """,
                """
                System.Math.Max(
                    System.Math.Min(
                        1,
                        2
                    ),
                    3
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment | TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_owned_comment_boundaries_select_entry_comma_and_closer_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine↓(/* opener */
                // format
                "{0}{1}" // format tail

                , 1

                /* separator */ , 2 /* trailing
                 unchanged */

                    // closer
                    )↑;
                """,
                """
                System.Console.WriteLine(/* opener */
                    // format
                    "{0}{1}" // format tail
                    ,
                    1
                    /* separator */
                    ,
                    2 /* trailing
                 unchanged */
                // closer
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_whitespace_only_empty_list_removes_gaps_without_joining_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine↓(


                    )↑;
                """,
                """
                System.Console.WriteLine(
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_empty_creation_aligns_interior_comment_with_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    object value = new↓(

                        // reserved

                         )↑;
                }
                """,
                """
                class C
                {
                    object value = new(
                    // reserved
                    );
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_multiline_argument_chops_list_without_shifting_literal_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """"
                System.Console.WriteLine↓("""
                  first

                  last
                  """)↑;
                """",
                """"
                System.Console.WriteLine(
                    """
                  first

                  last
                  """
                );
                """"
            );
}

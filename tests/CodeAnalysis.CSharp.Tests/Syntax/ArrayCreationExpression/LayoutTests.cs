using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayCreationExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_compact_separated_empty_and_canonical_multiline_initializers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int[] compact = new int[] { 1, 2 };

                int[] separatedEmpty =
                    new int[]
                    { };

                int[] multiline =
                    new int[]
                    {
                        1,
                        2
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_initializer_starts_own_line_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] trailing =
                    ↓new int[] {
                        1
                    }↑;

                int[] separated =
                    ↓new int[]

                        {
                        1
                    }↑;
            }
            """,
            """
            class C
            {
                int[] trailing =
                    new int[]
                    {
                        1
                    };

                int[] separated =
                    new int[]
                    {
                        1
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_predicted_multiline_initializer_starts_own_line_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] values =
                    ↓new int[] { 10000, 20000, 30000, 40000, 50000, 60000, 70000 }↑;
            }
            """,
            """
            class C
            {
                int[] values =
                    new int[]
                    {
                        10000,
                        20000,
                        30000,
                        40000,
                        50000,
                        60000,
                        70000
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_omitted_initializer_ranks_and_guarded_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int[] sized = new int[3];

                int[,] multidimensional = new int[2, 3];

                int[][] jagged = new int[2][];

                int[] guarded =
                    new // keep
                        int[3];

                int[] guardedInitializer =
                    new // keep
                        int[]
                    { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "new / type join"
        )
    ]
    public Task Fix_whitespace_only_new_type_break_joins_with_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] sized =
                    ↓new

                        int[3]↑;

                int[,] multidimensional =
                    ↓new
                    int[2, 3]↑;

                int[] initializer =
                    ↓new
                        int[] { 1 }↑;
            }
            """,
            """
            class C
            {
                int[] sized =
                    new int[3];

                int[,] multidimensional =
                    new int[2, 3];

                int[] initializer =
                    new int[] { 1 };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_type_stays_at_creation_continuation_and_moves_initializer_below() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] sized =
                    ↓new // keep
                    int[3]↑;

                int[] gap =
                    ↓new // keep

                            int[3]↑;

                int[] initializer =
                    ↓new // keep
                    int[] { }↑;
            }
            """,
            """
            class C
            {
                int[] sized =
                    new // keep
                        int[3];

                int[] gap =
                    new // keep
                        int[3];

                int[] initializer =
                    new // keep
                        int[]
                    { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_after_new_and_before_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] values = ↓new int[]{ 1 }↑;
                (int, int)[] pairs = ↓new(int, int)[1]↑;
            }
            """,
            """
            class C
            {
                int[] values = new int[] { 1 };
                (int, int)[] pairs = new (int, int)[1];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_after_new_and_before_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] values = ↓new	 int[]  { 1 }↑;
            }
            """,
            """
            class C
            {
                int[] values = new int[] { 1 };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_joined_omitted_rank_keeps_compact_initializer_on_the_value_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    var values = new int↓[
                    ]↑ { 1 };
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    var values = new int[] { 1 };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_rank_break_keeps_compact_initializer_on_the_value_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int[] p = new ↓int
                        []↑ { 1 };
                }
                """,
                """
                class C
                {
                    int[] p = new int[] { 1 };
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrefixUnaryExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_operand_break_joins_but_comment_keeps_operand_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                unsafe int M(int n, bool b, int* p)
                {
                    b = ↓!
                        b↑;

                    ↓++
                            n↑;

                    System.Index i = ↓^

                        1↑;

                    return ↓* // keep
                    p↑;
                }
            }
            """,
            """
            class C
            {
                unsafe int M(int n, bool b, int* p)
                {
                    b = !b;

                    ++n;

                    System.Index i = ^1;

                    return * // keep
                        p;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_after_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                unsafe void M(int n, bool b)
                {
                    n = ↓- 	n↑;
                    b = ↓!  b↑;
                    n = ↓~ n↑;
                    ↓--  n↑;
                    int* p = ↓&  n↑;
                }
            }
            """,
            """
            class C
            {
                unsafe void M(int n, bool b)
                {
                    n = -n;
                    b = !b;
                    n = ~n;
                    --n;
                    int* p = &n;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_single_space_keeping_adjacent_operators_apart() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M(int x) => - -x;
                int N(int x) => + +x;
                int O(int x) => - --x;
                int P(int x) => + ++x;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_excess_whitespace_between_adjacent_operators_keeps_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) => ↓-  -x↑;
            }
            """,
            """
            class C
            {
                int M(int x) => - -x;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_whitespace_between_operators_that_cannot_merge_is_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool b) => ↓! !b↑;
                int N(int x) => ↓~ ~x↑;
                unsafe int O(int x) => ↓* &x↑;
            }
            """,
            """
            class C
            {
                bool M(bool b) => !!b;
                int N(int x) => ~~x;
                unsafe int O(int x) => *&x;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_whitespace_only_break_between_adjacent_operators_joins_with_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    x = ↓-
                        -x↑;
                }
            }
            """,
            """
            class C
            {
                void M(int x)
                {
                    x = - -x;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "A joined operand break does not expand the arrow clause"
    )]
    public Task Fix_joined_unary_operand_keeps_arrow_clause_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) ↓=> -
                    x↑;
            }
            """,
            """
            class C
            {
                int M(int x) => -x;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ParenthesizedExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "A joined operand break does not expand the parentheses"
    )]
    public Task Fix_joined_unary_operand_keeps_parentheses_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) ↓=> (-
                    x)↑;
            }
            """,
            """
            class C
            {
                int M(int x) => (-x);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "A joined operand break does not expand the if header"
    )]
    public Task Fix_joined_unary_operand_keeps_if_header_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool flag)
                {
                    ↓if (!
                        flag) return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool flag)
                {
                    if (!flag)
                        return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PrefixUnaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Await operand lexed as a keyword"
    )]
    public Task No_diagnostic_for_prefix_operator_joined_with_await_operand() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<bool> M() => !await Task.FromResult(true);

                async Task<int> N() => -await Task.FromResult(1);

                async Task<int> O() => ~await Task.FromResult(1);
            }
            """
        );
}

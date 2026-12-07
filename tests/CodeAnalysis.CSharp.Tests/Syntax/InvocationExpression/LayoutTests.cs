using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InvocationExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_attached_conditional_and_multiline_generic_callees() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static T Id<T>(T value) => value;

                void M(int value, string text)
                {
                    System.Math.Abs(value);
                    text?.CompareTo(text);

                    Id<
                        int
                    >(value);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_callee_opener_boundaries_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value, string text)
                {
                    ↓System.Math.Abs
                        (value)↑;

                    ↓System.Math.Max

                        (
                            value,
                            value
                        )↑;

                    text?↓.CompareTo
                        (text)↑;
                }
            }
            """,
            """
            class C
            {
                void M(int value, string text)
                {
                    System.Math.Abs(value);

                    System.Math.Max(
                        value,
                        value
                    );

                    text?.CompareTo(text);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_opener_uses_one_level_below_callee_last_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓System.Math.Abs // guard
                    (value)↑;

                    ↓value
                        .CompareTo // guard
                    (value)↑;
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    System.Math.Abs // guard
                        (value);

                    value
                        .CompareTo // guard
                            (value);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_argument_list_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓M  	 ()↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    M();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_argument_break_keeps_two_hop_chain_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(C items, bool done)
                    {
                        items.FilterBy(↓!
                            done↑).OrderBy(0);
                    }

                    C FilterBy(bool f) => this;

                    C OrderBy(int x) => this;
                }
                """,
                """
                class C
                {
                    void M(C items, bool done)
                    {
                        items.FilterBy(!done).OrderBy(0);
                    }

                    C FilterBy(bool f) => this;

                    C OrderBy(int x) => this;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_suppressed_nested_call_chain_argument_expands_outer_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class Box
                {
                    Box? FilterBy(Box? other) => this;

                    Box? OrderBy(int value) => this;

                    Box? M(Box items, Box other, int value) ↓=> items.FilterBy(other.FilterBy(other).OrderBy(value)!).OrderBy(value)↑;
                }
                """,
                """
                class Box
                {
                    Box? FilterBy(Box? other) => this;

                    Box? OrderBy(int value) => this;

                    Box? M(Box items, Box other, int value) =>
                        items
                            .FilterBy(
                                other.FilterBy(other).OrderBy(value)!
                            )
                            .OrderBy(value);
                }
                """
            );
}

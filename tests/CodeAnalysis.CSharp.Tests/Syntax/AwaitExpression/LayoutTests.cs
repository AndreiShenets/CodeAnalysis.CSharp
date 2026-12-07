using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AwaitExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AwaitExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_inline_guarded_and_multiline_operands_without_extra_level() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    await t;

                    await // keep
                        t;

                    var value =
                        await t;

                    return await Task.FromResult(
                        value
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AwaitExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_operand_break_joins_but_comment_keeps_operand_at_await_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    ↓await

                                t↑;

                    return ↓await // value

                    t↑;
                }
            }
            """,
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    await t;

                    return await // value
                        t;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AwaitExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_operand_after_separated_await_continues_the_await_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    return
                        ↓await // keep
                                t↑;
                }
            }
            """,
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    return
                        await // keep
                            t;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AwaitExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.None
        )
    ]
    public Task Fix_whitespace_only_break_after_separated_await_joins_operand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    return
                        ↓await
                            t↑;
                }
            }
            """,
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    return
                        await t;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AwaitExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_after_await() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.Threading.Tasks.Task task)
                {
                    ↓await(task)↑;
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.Threading.Tasks.Task task)
                {
                    await (task);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AwaitExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_after_await() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.Threading.Tasks.Task task)
                {
                    ↓await	 task↑;
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.Threading.Tasks.Task task)
                {
                    await task;
                }
            }
            """
        );
}

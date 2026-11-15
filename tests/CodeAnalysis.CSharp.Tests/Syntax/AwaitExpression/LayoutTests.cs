using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AwaitExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AwaitExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_spacing_separated_operand_and_multiline_operand_without_extra_level() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t)
                {
                    await  t;

                    await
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
    [TestArea(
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
    )]
    public Task Fix_separated_operand_uses_await_baseline_plus_one_and_removes_gaps() =>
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
                    await
                        t;

                    return await // value
                        t;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AwaitExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_separated_operand_after_separated_await_continues_the_await_line() =>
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
                        await
                            t;
                }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(RefExpressionSyntax),
            typeof(LocalDeclarationStatementSyntax),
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
    public Task Fix_whitespace_only_operand_break_joins_but_comment_keeps_operand_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ref int M(ref int r, int[] a)
                {
                    ref int x = ↓ref
                        r↑;

                    ref int y = ↓ref

                            a[0]↑;

                    return ↓ref // keep
                    x↑;
                }
            }
            """,
            """
            class C
            {
                ref int M(ref int r, int[] a)
                {
                    ref int x = ref r;

                    ref int y = ref a[0];

                    return ref // keep
                        x;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefExpressionSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_after_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ref int M(ref int r)
                {
                    ref int x = ↓ref  	r↑;
                    return ↓ref   x↑;
                }
            }
            """,
            """
            class C
            {
                ref int M(ref int r)
                {
                    ref int x = ref r;
                    return ref x;
                }
            }
            """
        );
}

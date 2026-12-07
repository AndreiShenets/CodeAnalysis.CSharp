using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DeclarationExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(DeclarationExpressionSyntax),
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
    public Task Fix_whitespace_only_designation_break_joins_but_comment_keeps_designation_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(out int value)
                {
                    ↓var

                        (a, b)↑ = (1, 2);

                    ↓var // keep
                    (c, d) = (a, b)↑;

                    M(out ↓int
                            result↑);

                    value = result + c + d;
                }
            }
            """,
            """
            class C
            {
                void M(out int value)
                {
                    var (a, b) = (1, 2);

                    var // keep
                        (c, d)
                        = (a, b);

                    M(out int result);

                    value = result + c + d;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DeclarationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_before_designation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(out int value)
                {
                    ↓var  	(a, b)↑ = (1, 2);
                    M(out ↓int   result↑);
                    value = result + a + b;
                }
            }
            """,
            """
            class C
            {
                void M(out int value)
                {
                    var (a, b) = (1, 2);
                    M(out int result);
                    value = result + a + b;
                }
            }
            """
        );
}

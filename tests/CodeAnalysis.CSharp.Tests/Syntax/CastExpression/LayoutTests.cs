using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CastExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CastExpressionSyntax),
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
                long M(object o, int n)
                {
                    int x = ↓(int)
                        o↑;

                    long y = ↓(long)

                                n↑;

                    return ↓(long) // keep
                    x↑;
                }
            }
            """,
            """
            class C
            {
                long M(object o, int n)
                {
                    int x = (int)o;

                    long y = (long)n;

                    return (long) // keep
                        x;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CastExpressionSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_inside_and_after_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object o, int n)
                {
                    int x = ↓( int )o↑;
                    long y = ↓(long) 	n↑;
                    object z = ↓(object)  (n)↑;
                }
            }
            """,
            """
            class C
            {
                void M(object o, int n)
                {
                    int x = (int)o;
                    long y = (long)n;
                    object z = (object)(n);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CastExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_whitespace_only_breaks_inside_type_parentheses_join() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(object o)
                    {
                        int x = ↓(
                            int
                        )o↑;
                        int y = 2;
                    }
                }
                """,
                """
                class C
                {
                    void M(object o)
                    {
                        int x = (int)o;
                        int y = 2;
                    }
                }
                """
            );
}

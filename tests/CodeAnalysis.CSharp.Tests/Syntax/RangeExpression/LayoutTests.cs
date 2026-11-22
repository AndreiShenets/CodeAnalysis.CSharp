using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RangeExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(RangeExpressionSyntax),
        typeof(LocalDeclarationStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_operator_breaks_join_but_comment_keeps_operator_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Range M(int start, int end)
                {
                    System.Range a = ↓start
                        ..
                            end↑;

                    System.Range b = ↓..

                        ^1↑;

                    return ↓start // keep
                    ..end↑;
                }
            }
            """,
            """
            class C
            {
                System.Range M(int start, int end)
                {
                    System.Range a = start..end;

                    System.Range b = ..^1;

                    return start // keep
                        ..end;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RangeExpressionSyntax),
        typeof(LocalDeclarationStatementSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_around_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] items, int start)
                {
                    System.Range a = ↓start .. 	^1↑;
                    System.Range b = ↓start  ..↑;
                    int[] c = items[↓..  2↑];
                }
            }
            """,
            """
            class C
            {
                void M(int[] items, int start)
                {
                    System.Range a = start..^1;
                    System.Range b = start..;
                    int[] c = items[..2];
                }
            }
            """
        );
}

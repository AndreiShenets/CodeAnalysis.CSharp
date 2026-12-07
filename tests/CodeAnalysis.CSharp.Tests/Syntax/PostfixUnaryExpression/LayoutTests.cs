using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PostfixUnaryExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(PostfixUnaryExpressionSyntax),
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
    public Task Fix_whitespace_only_operator_break_joins_but_comment_keeps_operator_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable

            class C
            {
                string M(int n, string? s)
                {
                    ↓n

                        ++↑;

                    ↓n // keep
                    --↑;

                    return ↓s
                            !↑;
                }
            }
            """,
            """
            #nullable enable

            class C
            {
                string M(int n, string? s)
                {
                    n++;

                    n // keep
                        --;

                    return s!;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PostfixUnaryExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_before_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable

            class C
            {
                string M(int n, string? s)
                {
                    ↓n 	++↑;
                    ↓n  --↑;
                    return ↓s !↑;
                }
            }
            """,
            """
            #nullable enable

            class C
            {
                string M(int n, string? s)
                {
                    n++;
                    n--;
                    return s!;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PostfixUnaryExpressionSyntax),
            typeof(MemberAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_keeps_separated_null_forgiving_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class N
            {
                public N Next => this;
            }

            class C
            {
                N M(N? a, N? b) =>
                    (↓a ??  b↑)
                        !.Next;
            }
            """,
            """
            class N
            {
                public N Next => this;
            }

            class C
            {
                N M(N? a, N? b) =>
                    (a ?? b)
                        !.Next;
            }
            """
        );
}

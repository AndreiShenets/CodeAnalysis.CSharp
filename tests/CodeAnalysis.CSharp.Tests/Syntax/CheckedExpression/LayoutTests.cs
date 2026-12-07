using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CheckedExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CheckedExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_canonical_multiline_checked_expressions() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M(int x, int y)
                {
                    var compact = checked(x + y);
                    var uncheckedValue = unchecked(x);

                    var authored =
                        checked(
                            x + y
                        );

                    return compact + uncheckedValue + authored;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CheckedExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_keyword_break_joins_and_authored_break_takes_canonical_shape() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x, int y)
                {
                    var joined =
                        ↓checked

                        (x + y)↑;

                    var separated =
                        ↓unchecked(x + y

                            )↑;

                    return joined + separated;
                }
            }
            """,
            """
            class C
            {
                int M(int x, int y)
                {
                    var joined =
                        checked(x + y);

                    var separated =
                        unchecked(
                            x + y
                        );

                    return joined + separated;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CheckedExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_content_predicted_multiline_expands_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return ↓checked(isA || isB || isC || isD)↑;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return checked(
                        isA
                        || isB
                        || isC
                        || isD
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CheckedExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_and_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int A = ↓checked 	(  1  )↑;
                int B = ↓unchecked  (  2  )↑;
            }
            """,
            """
            class C
            {
                int A = checked(1);
                int B = unchecked(2);
            }
            """
        );
}

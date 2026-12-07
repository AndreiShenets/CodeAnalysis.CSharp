using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MakeRefExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(MakeRefExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_canonical_multiline_makeref_expressions() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    var compact = __makeref(x);

                    var authored =
                        __makeref(
                            x
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MakeRefExpressionSyntax),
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
                void M(int x)
                {
                    var joined =
                        ↓__makeref

                        (x)↑;

                    var separated =
                        ↓__makeref(x

                            )↑;
                }
            }
            """,
            """
            class C
            {
                void M(int x)
                {
                    var joined =
                        __makeref(x);

                    var separated =
                        __makeref(
                            x
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MakeRefExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_and_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    int x = 0;
                    var reference = ↓__makeref  ( x	)↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    int x = 0;
                    var reference = __makeref(x);
                }
            }
            """
        );
}

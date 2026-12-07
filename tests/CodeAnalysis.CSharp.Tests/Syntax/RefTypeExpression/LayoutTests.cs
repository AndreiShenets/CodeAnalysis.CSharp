using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefTypeExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(RefTypeExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_canonical_multiline_reftype_expressions() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var compact = __reftype(r);

                    var authored =
                        __reftype(
                            r
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeExpressionSyntax),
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
                void M(System.TypedReference r)
                {
                    var joined =
                        ↓__reftype

                        (r)↑;

                    var separated =
                        ↓__reftype(r

                            )↑;
                }
            }
            """,
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var joined =
                        __reftype(r);

                    var separated =
                        __reftype(
                            r
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeExpressionSyntax),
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
                void M(System.TypedReference r)
                {
                    var type = ↓__reftype 	(  r  )↑;
                }
            }
            """,
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var type = __reftype(r);
                }
            }
            """
        );
}

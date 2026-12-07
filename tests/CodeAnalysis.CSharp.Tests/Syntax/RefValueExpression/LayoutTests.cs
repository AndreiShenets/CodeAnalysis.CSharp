using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefValueExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(RefValueExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_canonical_multiline_refvalue_expressions() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var compact = __refvalue(r, int);

                    var authored =
                        __refvalue(
                            r,
                            int
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefValueExpressionSyntax),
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
    public Task Fix_whitespace_only_keyword_break_joins_and_authored_break_puts_each_entry_on_its_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var joined =
                        ↓__refvalue

                        (r, int)↑;

                    var separated =
                        ↓__refvalue(r,

                            int)↑;

                    var comma =
                        ↓__refvalue(
                            r

                            , int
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
                        __refvalue(r, int);

                    var separated =
                        __refvalue(
                            r,
                            int
                        );

                    var comma =
                        __refvalue(
                            r,
                            int
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefValueExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_parentheses_and_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var value = ↓__refvalue 	(  r  ,  int  )↑;
                }
            }
            """,
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var value = __refvalue(r, int);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefValueExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_keyword_parentheses_and_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var value = ↓__refvalue(r,int)↑;
                }
            }
            """,
            """
            class C
            {
                void M(System.TypedReference r)
                {
                    var value = __refvalue(r, int);
                }
            }
            """
        );
}

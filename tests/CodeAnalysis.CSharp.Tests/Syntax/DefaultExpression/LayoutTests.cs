using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DefaultExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(DefaultExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_spaced_and_canonical_multiline_default_expressions() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    var compact = default(int);
                    var spaced = default ( int );

                    var authored =
                        default(
                            int
                        );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(DefaultExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_keyword_break_joins_and_authored_break_takes_canonical_shape() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    var joined =
                        ↓default

                        (int)↑;

                    var separated =
                        ↓default(int

                            )↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    var joined =
                        default(int);

                    var separated =
                        default(
                            int
                        );
                }
            }
            """
        );
}

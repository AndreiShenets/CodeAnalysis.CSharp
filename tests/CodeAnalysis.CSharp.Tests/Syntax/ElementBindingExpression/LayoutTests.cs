using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ElementBindingExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ElementBindingExpressionSyntax),
            typeof(ConditionalAccessExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_multiline_and_hop_attached_bindings() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C this[int first, int second] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value, int first, int second)
                {
                    var compact = items?[first, second];

                    var multiline =
                        items?[
                            first,
                            second
                        ];

                    var attached =
                        items
                            .FilterBy(value)?[first, second]
                            .OrderBy(value);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ElementBindingExpressionSyntax),
            typeof(ConditionalAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_binding_list_chops_at_question_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int first, int second] => this;

                void M(C items, int first, int second)
                {
                    var value =
                        items?↓[first,
                    second]↑;
                }
            }
            """,
            """
            class C
            {
                C this[int first, int second] => this;

                void M(C items, int first, int second)
                {
                    var value =
                        items?[
                            first,
                            second
                        ];
                }
            }
            """
        );
}

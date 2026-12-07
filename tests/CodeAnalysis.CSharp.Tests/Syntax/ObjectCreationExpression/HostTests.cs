using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ObjectCreationExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_inline_creation_places_initializer_at_host_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A { get; set; }
            }

            class C
            {
                P M()
                {
                    return ↓new P {
                        A = 1
                    }↑;
                }
            }
            """,
            """
            class P
            {
                public int A { get; set; }
            }

            class C
            {
                P M()
                {
                    return new P
                    {
                        A = 1
                    };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_predicted_multiline_creation_moves_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public P(System.Func<int> f) { }
            }

            class C
            {
                object value ↓= new P(() => { return 1; })↑;
            }
            """,
            """
            class P
            {
                public P(System.Func<int> f) { }
            }

            class C
            {
                object value =
                    new P(
                        () =>
                        {
                            return 1;
                        }
                    );
            }
            """
        );
}

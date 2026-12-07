using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ImplicitObjectCreationExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ImplicitObjectCreationExpressionSyntax),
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
                P value ↓= new(() => { return 1; })↑;
            }
            """,
            """
            class P
            {
                public P(System.Func<int> f) { }
            }

            class C
            {
                P value =
                    new(
                        () =>
                        {
                            return 1;
                        }
                    );
            }
            """
        );
}

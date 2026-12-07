using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousObjectMemberDeclarator;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_predicted_multiline_value_expands_creation_and_moves_below_equals_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object item ↓= new { Inner = new { A = 1, B = 2, C = 3, D = 4 } }↑;
            }
            """,
            """
            class C
            {
                object item =
                    new
                    {
                        Inner =
                            new
                            {
                                A = 1,
                                B = 2,
                                C = 3,
                                D = 4
                            }
                    };
            }
            """
        );
}

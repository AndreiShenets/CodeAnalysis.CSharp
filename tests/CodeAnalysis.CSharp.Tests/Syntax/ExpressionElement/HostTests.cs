using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionElement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ExpressionElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_predicted_multiline_expression_expands_collection_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Func<int, int>[] values =
                    ↓[x => { return x; }]↑;
            }
            """,
            """
            class C
            {
                System.Func<int, int>[] values =
                    [
                        x =>
                        {
                            return x;
                        }
                    ];
            }
            """
        );
}

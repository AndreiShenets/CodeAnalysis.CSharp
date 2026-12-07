using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SpreadElement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(SpreadElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_predicted_multiline_operand_expands_collection_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int[] M(System.Func<int, int> f) => [];

                int[] values =
                    ↓[.. M(x => { return x; })]↑;
            }
            """,
            """
            class C
            {
                static int[] M(System.Func<int, int> f) => [];

                int[] values =
                    [
                        .. M(
                            x =>
                            {
                                return x;
                            }
                        )
                    ];
            }
            """
        );
}

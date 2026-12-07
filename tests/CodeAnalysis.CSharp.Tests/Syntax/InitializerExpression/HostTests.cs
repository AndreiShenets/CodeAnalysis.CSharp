using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InitializerExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(AssignmentExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_nested_multiline_body_moves_below_equals_at_assignment_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Inner
            {
                public int X { get; set; }
            }

            class P
            {
                public Inner Inner { get; } = new();
            }

            class C
            {
                object value =
                    new P
                    {
                        ↓Inner = {
                            X = 1
                        }↑
                    };
            }
            """,
            """
            class Inner
            {
                public int X { get; set; }
            }

            class P
            {
                public Inner Inner { get; } = new();
            }

            class C
            {
                object value =
                    new P
                    {
                        Inner =
                            {
                                X = 1
                            }
                    };
            }
            """
        );
}

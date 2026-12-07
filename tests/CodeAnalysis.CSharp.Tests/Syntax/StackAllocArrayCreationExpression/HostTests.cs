using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StackAllocArrayCreationExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_nested_span_argument() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static void Use(System.Span<int> values)
                {
                }

                void M()
                {
                    Use(stackalloc int[3]);

                    Use(stackalloc int[] { 1, 2 });
                }
            }
            """
        );
}

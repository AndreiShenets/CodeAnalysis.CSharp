using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PointerType;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_overlong_pointer_without_owned_width_reduction() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                struct LongTypeNameForWidth
                {
                }

                unsafe class C
                {
                    System.Type type =
                        typeof(LongTypeNameForWidth**);
                }
                """
            );
}

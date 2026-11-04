using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FieldDeclaration;

public partial class WidthTests
{
    [Test]
    [TestArea(
        typeof(FieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 42
    )]
    public Task Fix_field_attribute_separation_precedes_lambda_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] System.Func<int> f = [System.Obsolete]
                    () => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
                }
                """
            );
}

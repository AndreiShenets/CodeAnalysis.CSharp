using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorInitializer;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ConstructorInitializerSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 32,
        Items = ItemCount.Single
    )]
    public Task Fix_keyword_indentation_before_argument_width_preserves_short_attached_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C(string value) ↓:
                                                base(value)↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C(string value) :
                        base(value)
                    { }
                }
                """
            );
}

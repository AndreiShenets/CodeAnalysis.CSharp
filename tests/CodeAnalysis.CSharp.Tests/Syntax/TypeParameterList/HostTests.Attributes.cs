using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterList;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Historical attribute exterior/list/constraint reconciliation, not plain list-start normalization"
    )]
    public Task Fix_attribute_exterior_rebaselines_generic_method_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<[A]
                T>() where T : class { }
                }
                class AAttribute : System.Attribute { }↑
                """,
                """
                class C
                {
                    void M<
                        [A]
                        T
                    >()
                        where T : class
                    { }
                }

                class AAttribute : System.Attribute { }
                """
            );
}

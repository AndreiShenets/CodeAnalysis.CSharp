using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConversionOperatorDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_confirmed_header_continuation_and_attached_list_use_one_structural_context() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                struct S
                {
                    ↓public
                 static implicit operator int(
                S value
                ) => 0;↑
                }
                """,
                """
                struct S
                {
                    public
                        static implicit operator int(
                            S value
                        )
                            => 0;
                }
                """
            );
}

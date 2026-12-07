using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OperatorDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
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
                class C
                {
                    ↓public
                 static C operator +(
                C first,
                C second
                ) => first;↑
                }
                """,
                """
                class C
                {
                    public
                        static C operator +(
                            C first,
                            C second
                        )
                            => first;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_extension_block_operator_continuation_uses_nested_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C { }

                static class E
                {
                    extension(C)
                    {
                        ↓public
                    static C operator -(C value) => value;↑
                    }
                }
                """,
                """
                class C { }

                static class E
                {
                    extension(C)
                    {
                        public
                            static C operator -(C value) => value;
                    }
                }
                """
            );
}

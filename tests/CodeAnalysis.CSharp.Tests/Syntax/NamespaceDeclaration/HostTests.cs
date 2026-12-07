using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NamespaceDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(NamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_child_expansion_reconciles_parent_spacing_without_broadening_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace Outer
                {
                    ↓namespace First { struct A { } }↑
                    ↓namespace Second { struct B { } }↑
                }
                """,
                """
                namespace Outer
                {
                    namespace First
                    {
                        struct A { }
                    }

                    namespace Second
                    {
                        struct B { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(NamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_nested_namespace_uses_structural_header_brace_entry_and_semicolon_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            namespace Outer
            {
                ↓namespace

            Inner { struct S { } }

                        ;↑
            }
            """,
            """
            namespace Outer
            {
                namespace
                    Inner
                {
                    struct S { }
                }
                ;
            }
            """
        );
}

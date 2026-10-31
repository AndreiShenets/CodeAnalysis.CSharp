using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.NamespaceDeclaration;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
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

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_composes_with_supported_children_at_namespace_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example { class C
                {
                    void M() { return; }
                } }↑
            """,
            """
            namespace Example
            {
                class C
                {
                    void M()
                    {
                        return;
                    }
                }
            }
            """
        );
}

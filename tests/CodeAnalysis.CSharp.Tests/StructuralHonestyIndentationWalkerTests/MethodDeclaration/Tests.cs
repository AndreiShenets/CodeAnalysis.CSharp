using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.MethodDeclaration;

public class Tests
{
    [Test]
    public async Task GetIndentCount_for_attached_list_uses_detached_type_parameter_component_start()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M
                        <T,
                U>(
                int value
                ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_attached_list_after_explicit_interface_name_break_in_any_query_order()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C : I
                {
                void I.
                 M(
                int value
                ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker childFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker parentFirst = new(CancellationToken.None);

        await Assert.That(childFirst.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(childFirst.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_detached_list_does_not_accumulate_header_breaks()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                public
                 void
                  M
                   (
                int value
                ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList.CloseParenToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_return_correct_value_for_in_class_declaration()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace TestNamespace
                {
                    class C
                    {
                        private static void M<T>(T param1, T param2) { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(node);

        await Assert.That(indentCount).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_return_correct_value_for_in_top_class_declaration()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace TestNamespace;

                class C
                {
                    private static void M<T>(T param1, T param2) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(node);

        await Assert.That(indentCount).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_nested_type_and_namespaces()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            namespace Outer
            {
                namespace Inner
                {
                    class C
                    {
                        class Nested
                        {
                            void M() { }
                        }
                    }
                }
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(4u);
    }

    [Test]
    public async Task GetIndentCount_for_struct_method()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            struct C
            {
                void M() { }
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_record_method()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            record C
            {
                void M() { }
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_interface_method_with_body()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            interface I
            {
                void M() { }
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_documented_attributed_method()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                // Exterior comment.
                /* Exterior
                   comment. */
                /// <summary>Does nothing.</summary>
                [System.Obsolete]
                [System.CLSCompliant(false)]
                public static void M() { }
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_in_class_declaration_with_tabs()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            namespace N
            {
            	class C
            	{
            		void M() { }
            	}
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_file_scoped_namespace_with_tabs()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            namespace N;
            class C
            {
            	void M() { }
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_declaration_with_mixed_indentation()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
             	  	void M() { }
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }
}

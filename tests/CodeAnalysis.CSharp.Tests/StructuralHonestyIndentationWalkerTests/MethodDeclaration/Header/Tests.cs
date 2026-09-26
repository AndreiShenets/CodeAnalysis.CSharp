using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.MethodDeclaration.Header;

public class Tests
{
    [Test]
    public async Task GetIndentCount_for_return_type_without_modifiers()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_return_type_after_multiple_modifier_lines()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                        static
                        void M()
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_under_indented_return_type()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public static
                void M()
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_over_indented_generic_return_type()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public static
                                System.Collections.Generic.List<int> M() => null;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_tuple_return_type()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                        (int First,
                int Second) M() => (1, 2);
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_ref_return_type()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int value;
                    public
                        ref int M() => ref value;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_ref_readonly_return_type()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int value;
                    public
                        ref readonly int M() => ref value;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_first_return_type_after_attributes_and_documentation()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    /// <summary>Does nothing.</summary>
                    [System.Obsolete(
                        "Old API")]
                    void M() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_explicit_interface_specifier()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable.Dispose()
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExplicitInterfaceSpecifier!)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_detached_type_parameter_list()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M
                        <T>()
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.TypeParameterList!)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_detached_parameter_list()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M
                        ()
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_successive_detached_lists_does_not_accumulate()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                        static
                        void
                        M
                        <T, U>
                        (T first, U second)
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_sibling_constraints_after_first_line_name()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M<T, U, V>()
                        where T : class
                        where U : class
                        where V : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[2])).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_sibling_constraints_after_continued_name()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public static void
                        M<T, U>()
                            where T : class
                            where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_constraints_ignores_detached_parameter_list_baseline()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M<T, U>
                        (
                T first, U second
                                )
                        where T : class
                        where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_constraints_ignores_comment_and_child_lines()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void
                        M<T, U>() where T :
                class

                /* second
                   constraint */
                            where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_is_independent_of_query_order()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                        void
                        M<T>()
                            where T : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker childFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker parentFirst = new(CancellationToken.None);

        await Assert.That(childFirst.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(parentFirst.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(childFirst.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(childFirst.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_preserves_cached_method_baseline_for_replaced_node()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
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

        MethodDeclarationSyntax replacement = node.WithIdentifier(SyntaxFactory.Identifier("N"));
        walker.UpdateKey(node, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Body!)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_return_type_after_attributes_and_split_modifiers()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    [System.Obsolete]
                    public
                        static
                        void M()
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_detached_parameters_after_attached_type_parameters()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M<T>
                        (T value)
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_header_nodes_ignores_directive_lines()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                #if true
                        static
                #else
                 virtual
                #endif
                        void
                        M<T>()
                #pragma warning disable CS0618
                            where T : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_does_not_share_continuation_state_between_sibling_methods()
    {
        ClassDeclarationSyntax type =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C
                {
                    public
                        void
                        M<T>()
                            where T : class
                    { }

                    void N() { }
                }
                """
            );

        MethodDeclarationSyntax first = (MethodDeclarationSyntax)type.Members[0];
        MethodDeclarationSyntax second = (MethodDeclarationSyntax)type.Members[1];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(first.ReturnType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(second.Body!)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(first.Body!)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(second)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_first_return_type_with_tabs()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	void M() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_flat_header_continuations_with_tabs()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	public
                		static
                		void
                		M
                		<T, U>
                		(T first, U second)
                	{ }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_inline_header_components_separated_with_tabs()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	public	static	void	M	<T>	() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList!)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_continued_name_constraints_with_tabs()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	void
                		M<T, U>()
                			where T : class
                			where U : class
                	{ }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_header_continuations_with_mixed_indentation()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	public
                 	void
                	  M
                 	 	<T>
                	 ()
                	{ }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
    }
}

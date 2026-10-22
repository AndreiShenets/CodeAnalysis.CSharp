using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.RefType;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_for_declaration_first_ref_type_parts()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    ref
                readonly
                int M() => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_inline_prefix_and_separated_internal_parts()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    public static ref
                readonly
                int M() => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_inline_internal_parts_uses_current_start_level()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    public ref readonly int M() => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_type_inline_with_continued_readonly()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    ref
                readonly int M() => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_continued_type_after_inline_readonly()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    ref readonly
                int M() => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_already_continued_ref_type_does_not_add_a_level()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    public
                        ref
                readonly
                int M() => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_multiple_preceding_host_continuations_does_not_accumulate()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    [System.Obsolete]
                    public
                        static
                        ref
                readonly
                int M() => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_nested_bodyless_method()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                namespace N
                {
                    class Outer
                    {
                        abstract class Inner
                        {
                            public
                                abstract
                                ref
                readonly
                int M();
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(4u);
    }

    [Test]
    public async Task GetIndentCount_for_ref_local()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        ref
                readonly
                int alias = ref value;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_scoped_wrapper_adds_no_level()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        scoped
                            ref
                readonly
                int alias = ref value;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_top_level_scoped_local()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                int value = 0;
                scoped ref
                readonly
                int alias = ref value;
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_preserves_scoped_and_declaration_current_levels_across_internal_queries()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        scoped ref
                readonly
                int alias = ref value;
                    }
                }
                """
            );

        ScopedTypeSyntax scopedType = (ScopedTypeSyntax)node.Parent!;
        VariableDeclarationSyntax declaration = (VariableDeclarationSyntax)scopedType.Parent!;
        StructuralHonestyIndentationWalker parentFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker childFirst = new(CancellationToken.None);

        await Assert.That(parentFirst.GetIndentCount(declaration.Parent)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(declaration)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(scopedType)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(parentFirst.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(parentFirst.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(scopedType)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(declaration)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(declaration.Parent)).IsEqualTo(2u);

        await Assert.That(childFirst.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(childFirst.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(childFirst.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(childFirst.GetIndentCount(scopedType)).IsEqualTo(2u);
        await Assert.That(childFirst.GetIndentCount(declaration)).IsEqualTo(2u);
        await Assert.That(childFirst.GetIndentCount(declaration.Parent)).IsEqualTo(2u);
        await Assert.That(childFirst.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(childFirst.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_for_initializer_uses_statement_host()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        for (
                            ref
                readonly
                int alias = ref value; false;) { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_with_explicit_part_context_transfer_preserves_separated_scoped_for_levels()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        for (
                            scoped
                            ref
                readonly
                int alias = ref value; false;) { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);

        RefTypeSyntax replacement = node.WithType(node.Type.WithAdditionalAnnotations(new SyntaxAnnotation()));
        walker.UpdateKey(node.ReadOnlyKeyword, replacement.ReadOnlyKeyword);
        walker.UpdateKey(node.Type, replacement.Type);
        walker.UpdateKey(node, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_with_explicit_part_context_transfer_preserves_inline_scoped_for_levels()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        for (
                            scoped ref readonly int alias = ref value; false;) { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(3u);

        RefTypeSyntax replacement = node.WithType(node.Type.WithAdditionalAnnotations(new SyntaxAnnotation()));
        walker.UpdateKey(node.ReadOnlyKeyword, replacement.ReadOnlyKeyword);
        walker.UpdateKey(node.Type, replacement.Type);
        walker.UpdateKey(node, replacement);

        await Assert.That(walker.GetIndentCount(replacement.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_inline_foreach_type_uses_statement_host()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M(System.Span<int> values)
                    {
                        foreach (ref
                readonly
                int item in values) { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_already_continued_foreach_type_does_not_add_a_level()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M(System.Span<int> values)
                    {
                        foreach (
                            ref
                readonly
                int item in values) { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_nested_local_function()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        void Outer()
                        {
                            static
                                ref
                readonly
                int Inner() => throw new System.Exception();
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(4u);
    }

    [Test]
    public async Task GetIndentCount_for_top_level_local_function()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                static
                    ref
                readonly
                int Local() => throw new System.Exception();
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_explicit_lambda_return()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var action = static
                            ref
                readonly
                int () => throw new System.Exception();
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_already_continued_lambda_uses_its_own_host_continuation()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var action =
                            static ref
                readonly
                int () => throw new System.Exception();
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.Parent)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_delegate_return()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    public
                        delegate
                        ref
                readonly
                int D();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_property_type()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    public
                        ref
                readonly
                int P => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_indexer_type()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    public ref
                readonly
                int this[int index] => throw new System.Exception();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_ref_field()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                ref struct C
                {
                    public
                        ref
                readonly
                int field;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_is_independent_of_internal_and_host_query_order()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        public
                            static
                            ref
                readonly
                int M() => throw new System.Exception();
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker childFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker parentFirst = new(CancellationToken.None);

        await Assert.That(childFirst.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(childFirst.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(childFirst.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(parentFirst.GetIndentCount(node.Parent)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(parentFirst.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(parentFirst.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(childFirst.GetIndentCount(node.Parent)).IsEqualTo(2u);
        await Assert.That(childFirst.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(parentFirst.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_with_explicit_part_context_transfer_preserves_uncached_ref_type_levels()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        ref
                readonly
                int M() => throw new System.Exception();
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        RefTypeSyntax replacement = node.WithType(SyntaxFactory.ParseTypeName("long").WithLeadingTrivia(node.Type.GetLeadingTrivia()));
        walker.UpdateKey(node.ReadOnlyKeyword, replacement.ReadOnlyKeyword);
        walker.UpdateKey(node.Type, replacement.Type);
        walker.UpdateKey(node, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_with_explicit_part_context_transfer_preserves_cached_ref_type_levels_across_replacements()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        public
                            ref
                readonly
                int M() => throw new System.Exception();
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);

        RefTypeSyntax replacement = node.WithType(SyntaxFactory.ParseTypeName("long").WithLeadingTrivia(node.Type.GetLeadingTrivia()));
        walker.UpdateKey(node.ReadOnlyKeyword, replacement.ReadOnlyKeyword);
        walker.UpdateKey(node.Type, replacement.Type);
        walker.UpdateKey(node, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Type)).IsEqualTo(3u);

        RefTypeSyntax secondReplacement = replacement.WithType(SyntaxFactory.ParseTypeName("short").WithLeadingTrivia(replacement.Type.GetLeadingTrivia()));
        walker.UpdateKey(replacement.ReadOnlyKeyword, secondReplacement.ReadOnlyKeyword);
        walker.UpdateKey(replacement.Type, secondReplacement.Type);
        walker.UpdateKey(replacement, secondReplacement);

        await Assert.That(walker.GetIndentCount(secondReplacement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(secondReplacement.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(secondReplacement.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(secondReplacement.Type)).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_recalculates_parent_snapshot_then_explicitly_transfers_detached_ref_type_parts()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        public ref
                readonly
                int M() => throw new System.Exception();
                    }
                }
                """
            );

        RefTypeSyntax originalType = (RefTypeSyntax)node.ReturnType;
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(originalType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(originalType.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(originalType.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(originalType.Type)).IsEqualTo(3u);

        MethodDeclarationSyntax replacement = node.WithReturnType(originalType.WithLeadingTrivia(SyntaxFactory.LineFeed));
        walker.UpdateKey(node, replacement);
        RefTypeSyntax continuedType = (RefTypeSyntax)replacement.ReturnType;

        await Assert.That(walker.GetIndentCount(continuedType)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(continuedType.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(continuedType.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(continuedType.Type)).IsEqualTo(3u);

        RefTypeSyntax secondReplacement = continuedType.WithType(SyntaxFactory.ParseTypeName("long").WithLeadingTrivia(continuedType.Type.GetLeadingTrivia()));
        walker.UpdateKey(continuedType.ReadOnlyKeyword, secondReplacement.ReadOnlyKeyword);
        walker.UpdateKey(continuedType.Type, secondReplacement.Type);
        walker.UpdateKey(continuedType, secondReplacement);

        await Assert.That(walker.GetIndentCount(secondReplacement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(secondReplacement.RefKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(secondReplacement.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(secondReplacement.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(originalType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(originalType.RefKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(originalType.ReadOnlyKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(originalType.Type)).IsEqualTo(3u);
    }
}

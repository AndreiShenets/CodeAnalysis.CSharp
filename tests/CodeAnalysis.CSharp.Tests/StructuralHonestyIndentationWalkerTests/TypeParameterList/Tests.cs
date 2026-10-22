using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.TypeParameterList;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_for_list_parts_uses_opener_entries_and_closer_levels()
    {
        TypeParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<TypeParameterListSyntax>(
                """
                class C
                {
                    public static void
                M<T,
                U
                ,
                V
                >() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Parameters[0].Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Parameters[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Parameters[2])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Parameters.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Parameters.GetSeparator(1))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.GreaterThanToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.LessThanToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_method_lists_uses_attached_and_flat_detached_baselines()
    {
        ClassDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                abstract class C
                {
                    public abstract void M<T>();
                    public abstract
                void
                N
                <U>();
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_local_function_lists_uses_attached_and_flat_detached_baselines()
    {
        ClassDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C
                {
                    void M()
                    {
                        void Local<T>() { }
                        static
                void
                Other
                <U>() { }
                    }
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_class_lists_uses_attached_and_flat_detached_baselines()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    class C<T> { }
                    public
                class
                D
                <U> { }
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_struct_lists_uses_attached_and_flat_detached_baselines()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    struct C<T> { }
                    public
                struct
                D
                <U> { }
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_interface_lists_uses_attached_and_flat_detached_baselines()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    interface C<out T> { }
                    public
                interface
                D
                <in U> { }
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_record_lists_uses_attached_and_flat_detached_baselines()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    record C<T>;
                    public
                record
                D
                <U>;
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_record_class_lists_uses_attached_and_flat_detached_baselines()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    record class C<T>;
                    public
                record class
                D
                <U>;
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_record_struct_lists_uses_attached_and_flat_detached_baselines()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    record struct C<T>;
                    public
                record struct
                D
                <U>;
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_delegate_lists_uses_attached_and_flat_detached_baselines()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    delegate void D<T>();
                    public
                delegate void
                E
                <U>();
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_extension_lists_uses_attached_and_detached_baselines()
    {
        ClassDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                static class Extensions
                {
                    extension<T>(T value) { }
                    extension
                <U>(U value) { }
                }
                """
            );

        TypeParameterListSyntax[] lists = root.DescendantNodes().OfType<TypeParameterListSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[0].Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[0].GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lists[1].Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1].GreaterThanToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task UpdateKey_preserves_detached_list_context_for_replacement_children()
    {
        TypeParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<TypeParameterListSyntax>(
                """
                class C
                {
                    void M
                <T,
                U
                >() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        TypeParameterListSyntax replacement =
            list.WithLessThanToken(list.LessThanToken.WithTrailingTrivia(SyntaxFactory.LineFeed));

        walker.UpdateKey(list, replacement);

        await Assert.That(walker.GetIndentCount(replacement.Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Parameters.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.GreaterThanToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.LessThanToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
    }

    [Test]
    public async Task UpdateKey_recalculates_list_baseline_after_name_movement_in_replacement_parent()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M<T, U>() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(method.TypeParameterList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(method.TypeParameterList!.Parameters[0])).IsEqualTo(2u);

        MethodDeclarationSyntax replacement =
            method.WithReturnType(method.ReturnType.WithTrailingTrivia(SyntaxFactory.LineFeed));

        walker.UpdateKey(method, replacement);
        TypeParameterListSyntax list = replacement.TypeParameterList!;

        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.GreaterThanToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task UpdateKey_preserves_unchanged_attached_list_context_before_parent_detachment()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void
                M<T, U>() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        MethodDeclarationSyntax replacement = method.WithBody(SyntaxFactory.Block());
        walker.UpdateKey(method, replacement);
        TypeParameterListSyntax list = replacement.TypeParameterList!;
        walker.UpdateKey(method.TypeParameterList, list);

        await Assert.That(walker.GetIndentCount(list.Parameters[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Parameters.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.GreaterThanToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(2u);
    }

    [Test]
    public async Task UpdateKey_recalculates_list_baseline_after_opener_attachment_changes()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M
                <T,
                U>() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(method.TypeParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(method.TypeParameterList!.Parameters[0])).IsEqualTo(3u);

        MethodDeclarationSyntax replacement = method.WithIdentifier(method.Identifier.WithTrailingTrivia());
        walker.UpdateKey(method, replacement);
        TypeParameterListSyntax list = replacement.TypeParameterList!;

        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Parameters[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.GreaterThanToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(replacement.ParameterList)).IsEqualTo(1u);
    }
}

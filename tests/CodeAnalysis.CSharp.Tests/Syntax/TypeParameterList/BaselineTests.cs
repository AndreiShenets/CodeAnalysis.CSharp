using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterList;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters[0].Identifier))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.Parameters[1]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.Parameters[2]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters.GetSeparator(1)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.GreaterThanToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.LessThanToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(3u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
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

        TypeParameterListSyntax[] lists =
            root.DescendantNodes()
                .OfType<TypeParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
    }
}

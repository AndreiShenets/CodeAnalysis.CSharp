using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.TypeParameterConstraintClause;

public class Tests
{
    [Test]
    public async Task GetIndentCount_for_fitting_inline_siblings_inherits_preceding_component_start()
    {
        ClassDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C<T, U> where T : class, new() where U : class { }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(root.ConstraintClauses[0].Constraints[1])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(root.ConstraintClauses[0])).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(root.ConstraintClauses[1])).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(root.ConstraintClauses[1].ColonToken)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_clause_direct_parts_is_flat_beyond_where()
    {
        TypeParameterConstraintClauseSyntax clause =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                class C
                {
                    void
                M<T>()
                where
                T
                : class
                ,
                System.IDisposable,
                new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.WhereKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Name)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.ColonToken)).IsEqualTo(4u);
        foreach (SyntaxNodeOrToken part in clause.Constraints.GetWithSeparators())
        {
            await Assert.That(walker.GetIndentCount(part)).IsEqualTo(4u);
        }
    }

    [Test]
    public async Task GetIndentCount_for_inline_clause_inherits_continued_header_line()
    {
        TypeParameterConstraintClauseSyntax clause =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                class C
                {
                    public static void
                M<T>() where T : class,
                new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(clause.Name)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Constraints[1])).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_nested_type_hosts_and_delegate_uses_structural_name_baseline()
    {
        NamespaceDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    class C<T>
                where T : class { }
                    struct S<T>
                where T : class { }
                    interface I<T>
                where T : class { }
                    record R<T>
                where T : class;
                    record struct V<T>
                where T : class;
                    delegate void D<T>()
                where T : class;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        foreach (TypeParameterConstraintClauseSyntax clause in root.DescendantNodes().OfType<TypeParameterConstraintClauseSyntax>())
        {
            await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(2u);
            await Assert.That(walker.GetIndentCount(clause.ColonToken)).IsEqualTo(3u);
            await Assert.That(walker.GetIndentCount(clause.Constraints[0])).IsEqualTo(3u);
        }
    }

    [Test]
    public async Task GetIndentCount_for_extension_and_local_function_clause_contexts()
    {
        ClassDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                static class C
                {
                    extension<T>(T value)
                where T : class { }
                    void M()
                    {
                        void Local<U>()
                where U : class { }
                    }
                }
                """
            );

        TypeParameterConstraintClauseSyntax[] clauses = root.DescendantNodes().OfType<TypeParameterConstraintClauseSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(clauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(clauses[0].Constraints[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clauses[1].Constraints[0])).IsEqualTo(4u);
    }

    [Test]
    public async Task UpdateKey_preserves_detached_clause_context_and_recalculates_owned_offsets()
    {
        TypeParameterConstraintClauseSyntax clause =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                namespace N
                {
                    class C<T>
                        where T : class, new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        TypeParameterConstraintClauseSyntax replacement = clause.WithColonToken(clause.ColonToken.WithLeadingTrivia(SyntaxFactory.LineFeed));
        walker.UpdateKey(clause, replacement);
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.WhereKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Name)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Constraints.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Constraints[1])).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_recalculates_clause_baseline_after_actual_method_name_movement()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public void M<T>()
                        where T
                            : class,
                            new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(method.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(method.ConstraintClauses[0].Constraints[1])).IsEqualTo(3u);
        MethodDeclarationSyntax replacement = method.WithReturnType(method.ReturnType.WithTrailingTrivia(SyntaxFactory.LineFeed));
        walker.UpdateKey(method, replacement);

        await Assert.That(walker.GetIndentCount(replacement.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ConstraintClauses[0].Constraints[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(replacement.Body)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_placed_siblings_shares_name_continuation_baseline()
    {
        ClassDeclarationSyntax root =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C<T, U>
                    where T
                        : class,
                        new()
                    where U
                        : class
                { }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(root.ConstraintClauses[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(root.ConstraintClauses[1])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(root.ConstraintClauses[1].ColonToken)).IsEqualTo(2u);
    }
}

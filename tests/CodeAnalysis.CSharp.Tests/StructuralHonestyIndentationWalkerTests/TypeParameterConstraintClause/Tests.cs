using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.TypeParameterConstraintClause;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task UpdateKey_preserves_detached_clause_context_for_direct_parts()
    {
        TypeParameterConstraintClauseSyntax clause =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                class C
                {
                    void M<T>()
                        where T
                            : class,
                            new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        TypeParameterConstraintClauseSyntax replacement =
            clause.WithColonToken(clause.ColonToken.WithTrailingTrivia(SyntaxFactory.LineFeed));

        walker.UpdateKey(clause, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Name)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Constraints[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Constraints.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Constraints[1])).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_recalculates_clause_baseline_after_method_name_movement()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M<T>()
                        where T : class,
                new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(method.ConstraintClauses[0])).IsEqualTo(2u);

        MethodDeclarationSyntax replacement =
            method.WithReturnType(method.ReturnType.WithTrailingTrivia(SyntaxFactory.LineFeed));

        walker.UpdateKey(method, replacement);
        TypeParameterConstraintClauseSyntax clause = replacement.ConstraintClauses[0];

        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Name)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.ColonToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Constraints[1])).IsEqualTo(4u);
    }

    [Test]
    public async Task GetIndentCount_separated_parts_share_flat_clause_continuation()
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
                : // guard
                class
                ,
                new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.WhereKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Name)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.ColonToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Constraints[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Constraints.GetSeparator(0))).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Constraints[1])).IsEqualTo(4u);
    }

    [Test]
    public async Task GetIndentCount_inline_clause_inherits_continued_parameter_component()
    {
        TypeParameterConstraintClauseSyntax clause =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                class C
                {
                    void
                M<T>() where T : class, new() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(clause.WhereKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(clause.Name)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Constraints[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Constraints.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Constraints[1])).IsEqualTo(3u);
    }
}

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

[Skip("All current test classes are temporarily skipped.")]
public class ConstraintSectionStructuralTests
{
    [Test]
    public async Task Supported_local_function_absorbs_section_children_and_is_found_from_header()
    {
        LocalFunctionStatementSyntax function =
            CSharpSyntaxTree.ParseFirst<LocalFunctionStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        void Local<T>()
                where T : class { }
                    }
                }
                """
            );

        await Assert.That(SyntaxKind.LocalFunctionStatement.IsSupportedKind()).IsTrue();
        await Assert.That(function.IsSupportedNode()).IsTrue();
        await Assert.That(function.ConstraintClauses[0].Parent.FindNearestSupportedAncestor()).IsEqualTo(function);
        await Assert.That(function.ReturnType.FindNearestSupportedAncestor()).IsEqualTo(function);
    }

    [Test]
    public async Task GetIndentCount_uses_continued_local_name_and_not_constraint_descendant_closing_line()
    {
        LocalFunctionStatementSyntax function =
            CSharpSyntaxTree.ParseFirst<LocalFunctionStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        void
                Local<T, U>()
                where T : System.Collections.Generic.IEnumerable<
                  int
                  > where U : class,
                new() { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        TypeParameterConstraintClauseSyntax sibling = function.ConstraintClauses[1];

        await Assert.That(walker.GetIndentCount(function)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(function.Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(function.ConstraintClauses[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(sibling)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(sibling.Name)).IsEqualTo(5u);
        await Assert.That(walker.GetIndentCount(sibling.ColonToken)).IsEqualTo(5u);
        await Assert.That(walker.GetIndentCount(sibling.Constraints[1])).IsEqualTo(5u);
    }

    [Test]
    public async Task UpdateKey_preserves_local_declaration_context_and_recalculates_moved_clause_baseline()
    {
        LocalFunctionStatementSyntax function =
            CSharpSyntaxTree.ParseFirst<LocalFunctionStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        void Local<T>() where T : class, new() { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(function.ConstraintClauses[0])).IsEqualTo(2u);

        LocalFunctionStatementSyntax replacement =
            function.WithParameterList(
                function.ParameterList.WithCloseParenToken(
                    function.ParameterList.CloseParenToken.WithTrailingTrivia(SyntaxFactory.LineFeed)
                )
            );

        walker.UpdateKey(function, replacement);
        TypeParameterConstraintClauseSyntax clause = replacement.ConstraintClauses[0];

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Name)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.ColonToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Constraints[1])).IsEqualTo(4u);
    }
}

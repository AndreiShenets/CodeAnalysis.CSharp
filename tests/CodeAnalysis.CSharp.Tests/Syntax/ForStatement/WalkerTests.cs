using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForStatement;

public class WalkerTests
{
    [Test]
    public async Task Expanded_sections_later_list_entries_close_paren_and_embedded_statement_use_for_relative_levels()
    {
        ForStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ForStatementSyntax>(
                """
                class C
                {
                    void M(int i, int j, int n)
                    {
                        for (
                            i = 0,
                                j = n;
                            i < j;
                            i++,
                                j--
                        )
                            continue;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Initializers[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Initializers[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Incrementors[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Incrementors[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
    }

    [Test]
    public async Task Separated_declaration_and_its_declarators_continue_from_section_level()
    {
        ForStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ForStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        for (
                            int i = 0,
                                j = 10;
                            i < j;
                            i++
                        )
                        {
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        VariableDeclarationSyntax declaration = statement.Declaration!;

        await Assert.That(walker.GetIndentCount(declaration)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(declaration.Variables[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(2u);
    }

    [Test]
    public async Task Guarded_parens_and_empty_section_semicolon_use_for_baseline_plus_one_relative_levels()
    {
        ForStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ForStatementSyntax>(
                """
                class C
                {
                    void M(int i, int n)
                    {
                        for // keep
                            (
                                ;
                                i < n;
                            )
                            i++;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.FirstSemicolonToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(3u);
    }
}

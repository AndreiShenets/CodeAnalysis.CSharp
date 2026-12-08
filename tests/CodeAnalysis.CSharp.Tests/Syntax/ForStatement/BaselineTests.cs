using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForStatement;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(statement.Initializers[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.Initializers[1]))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(statement.Condition))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.Incrementors[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.Incrementors[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Statement))
            .IsEqualTo(3u);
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

        StructuralBaselines baselines = new();
        VariableDeclarationSyntax declaration = statement.Declaration!;

        await Assert.That(baselines.GetBaseline(declaration))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(declaration.Variables[1]))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(statement.Statement))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(statement.OpenParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.FirstSemicolonToken))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(statement.Condition))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(3u);
    }
}

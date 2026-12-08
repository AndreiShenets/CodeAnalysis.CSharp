using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchStatement;

public class BaselineTests
{
    [Test]
    public async Task Braces_use_switch_baseline_while_sections_and_their_statements_add_levels()
    {
        SwitchStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<SwitchStatementSyntax>(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value)
                        {
                            case 1:
                                break;
                        }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        SwitchSectionSyntax section = statement.Sections[0];

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(statement.OpenBraceToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseBraceToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(section))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(section.Statements[0]))
            .IsEqualTo(4u);
    }

    [Test]
    public async Task Inline_opener_places_separated_expression_one_level_in_and_closer_at_switch_baseline()
    {
        SwitchStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<SwitchStatementSyntax>(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (
                            value
                        )
                        {
                            default: break;
                        }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(statement.Expression))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Guarded_parens_use_switch_baseline_plus_one_around_separated_condition()
    {
        SwitchStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<SwitchStatementSyntax>(
                """
                class C
                {
                    void M(bool first, bool second)
                    {
                        switch // Keep.
                            (
                                first
                                && second
                            )
                        {
                            default: break;
                        }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(statement.OpenParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(statement.Expression))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.OpenBraceToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Tuple_governing_expression_has_no_switch_parens_and_continues_at_one_level_in()
    {
        SwitchStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<SwitchStatementSyntax>(
                """
                class C
                {
                    void M(int value)
                    {
                        switch
                            (value, value)
                        {
                            default: break;
                        }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(statement.OpenParenToken.RawKind)
            .IsEqualTo(0);

        await Assert.That(statement.CloseParenToken.RawKind)
            .IsEqualTo(0);

        await Assert.That(statement.Expression)
            .IsTypeOf<TupleExpressionSyntax>();

        await Assert.That(baselines.GetBaseline(statement.Expression))
            .IsEqualTo(3u);
    }
}

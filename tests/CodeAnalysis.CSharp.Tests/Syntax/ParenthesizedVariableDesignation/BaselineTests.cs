using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedVariableDesignation;

public class BaselineTests
{
    [Test]
    public async Task Inline_designation_uses_var_line_baseline_while_entries_and_commas_use_one_more_level()
    {
        ParenthesizedVariableDesignationSyntax designation =
            CSharpSyntaxTree.ParseFirst<ParenthesizedVariableDesignationSyntax>(
                """
                class C
                {
                    void M((int, int) pair)
                    {
                        var (
                first
                ,
                _
                            )
                            = pair;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(designation))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(designation.Variables[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(designation.Variables.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(designation.Variables[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(designation.CloseParenToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Separated_nested_designation_uses_outer_entry_level_as_its_baseline()
    {
        DeclarationExpressionSyntax declaration =
            CSharpSyntaxTree.ParseFirst<DeclarationExpressionSyntax>(
                """
                class C
                {
                    void M(((int, int), int) pair)
                    {
                        var (
                (
                id,
                code
                ),
                _
                )
                            = pair;
                    }
                }
                """
            );

        ParenthesizedVariableDesignationSyntax outer = (ParenthesizedVariableDesignationSyntax)declaration.Designation;

        ParenthesizedVariableDesignationSyntax nested =
            outer.Variables
                .OfType<ParenthesizedVariableDesignationSyntax>()
                .Single();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(nested))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(nested.Variables[0]))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(nested.Variables[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(nested.CloseParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(outer.CloseParenToken))
            .IsEqualTo(2u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterConstraintClause;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_separated_constraints_continue_one_level_past_colon()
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(clause))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(clause.WhereKeyword))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(clause.Name))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(clause.ColonToken))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(clause.Constraints[0]))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(clause.Constraints.GetSeparator(0)))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(clause.Constraints[1]))
            .IsEqualTo(5u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(clause))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(clause.WhereKeyword))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(clause.Name))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(clause.ColonToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(clause.Constraints[0]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(clause.Constraints.GetSeparator(0)))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(clause.Constraints[1]))
            .IsEqualTo(4u);
    }
}

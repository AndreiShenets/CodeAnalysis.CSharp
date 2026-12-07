using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.YieldStatement;

public class BaselineTests
{
    [Test]
    public async Task Separated_keyword_and_value_use_baseline_plus_one_and_guarded_terminators_use_statement_baseline()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    System.Collections.Generic.IEnumerable<int> M()
                    {
                        yield
                            return
                            1 // keep
                                ;
                        yield
                            break // keep
                                ;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        YieldStatementSyntax yieldReturn =
            (YieldStatementSyntax)method.Body
                !.Statements[0];

        YieldStatementSyntax yieldBreak =
            (YieldStatementSyntax)method.Body
                !.Statements[1];

        await Assert.That(baselines.GetBaseline(yieldReturn)).IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(yieldReturn.ReturnOrBreakKeyword))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(yieldReturn.Expression!))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(yieldReturn.SemicolonToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(yieldBreak.ReturnOrBreakKeyword))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(yieldBreak.SemicolonToken))
            .IsEqualTo(2u);
    }
}

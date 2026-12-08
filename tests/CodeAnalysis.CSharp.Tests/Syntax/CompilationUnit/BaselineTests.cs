using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CompilationUnit;

public class BaselineTests
{
    [Test]
    public async Task Root_entries_and_eof_have_zero_baseline_regardless_of_authored_indentation()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree
                .ParseText(
                    """
                        extern alias Example;
                      using System;
                          [assembly: CLSCompliant(true)]
                       [module: System.Security.UnverifiableCode]
                            Console.WriteLine(1);
                         class C { }
                           // EOF comment
                    """
                )
                .GetCompilationUnitRoot();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(root))
            .IsEqualTo(0u);

        foreach (SyntaxNode entry in root.ChildNodes())
        {
            await Assert.That(baselines.GetBaseline(entry))
                .IsEqualTo(0u);

            await Assert
                .That(baselines.GetBaseline(entry.GetFirstToken()))
                .IsEqualTo(0u);
        }

        await Assert.That(baselines.GetBaseline(root.EndOfFileToken))
            .IsEqualTo(0u);
    }
}

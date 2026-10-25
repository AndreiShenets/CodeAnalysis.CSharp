using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.CompilationUnit;

public class WalkerTests
{
    [Test]
    public async Task Root_entries_and_eof_have_zero_baseline_regardless_of_authored_indentation()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(root)).IsEqualTo(0u);

        foreach (SyntaxNode entry in root.ChildNodes())
        {
            await Assert.That(walker.GetIndentCount(entry)).IsEqualTo(0u);
            await Assert.That(walker.GetIndentCount(entry.GetFirstToken())).IsEqualTo(0u);
        }

        await Assert.That(walker.GetIndentCount(root.EndOfFileToken)).IsEqualTo(0u);
    }
}

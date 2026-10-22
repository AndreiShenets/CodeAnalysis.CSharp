using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.LocalFunctionStatement;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_for_constraints_after_continued_local_function_name()
    {
        LocalFunctionStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalFunctionStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        static
                            void Local<T, U>()
                                where T : class
                                where U : class
                        { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_return_correct_value_for_top_level_local_function()
    {
        LocalFunctionStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalFunctionStatementSyntax>(
                """
                using static System.Console;

                WriteLine("Done");
                ReadLine();

                static string M<T>(T param1, T param2) => string.Empty;
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(node);

        await Assert.That(indentCount).IsEqualTo(0u);
    }
}

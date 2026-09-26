using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.LocalFunctionStatement;

public class Tests
{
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

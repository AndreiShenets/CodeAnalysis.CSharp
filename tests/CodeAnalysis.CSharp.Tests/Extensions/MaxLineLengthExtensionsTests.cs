using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class MaxLineLengthExtensionsTests
{
    [Test]
    public async Task IsMaxLineLengthExceeded_returns_false_when_max_line_length_not_exceeded()
    {
        // LocalDeclarationStatementSyntax includes `;`
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsMaxLineLengthExceeded(120, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsMaxLineLengthExceeded_returns_false_when_max_line_length_is_on_edge()
    {
        // LocalDeclarationStatementSyntax includes `;`
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsMaxLineLengthExceeded(22, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsMaxLineLengthExceeded_returns_true_when_max_line_length_exceeded()
    {
        // LocalDeclarationStatementSyntax includes `;`
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsMaxLineLengthExceeded(21, CancellationToken.None)).IsTrue();
    }
}

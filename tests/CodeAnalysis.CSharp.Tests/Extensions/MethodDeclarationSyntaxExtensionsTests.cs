using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class MethodDeclarationSyntaxExtensionsTests
{
    [Test]
    public async Task ReformatNamePlacement_preserves_opaque_parameter_list_interior()
    {
        string before =
            """
            class C
            {
                public static void Method(
             ref
              int value
             ) { }
            }
            """;

        string after =
            """
            class C
            {
                public static void
                    Method(
             ref
              int value
             ) { }
            }
            """;

        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(before).GetCompilationUnitRoot();
        MethodDeclarationSyntax node = root.DescendantNodes().OfType<MethodDeclarationSyntax>().Single();
        FormattingOptions options = new(25, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatNamePlacement(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(root.ReplaceNode(node, result).ToFullString()).IsEqualTo(after);
        await Assert.That(changed).IsTrue();
    }

    [Test]
    public async Task ReformatExpressionBodyPlacement_changes_only_header_trivia()
    {
        string before =
            """
            class C
            {
                string M() /* header */ => /* body */ string.Concat(
              "first"
            )  ; // end
            }
            """;

        string after =
            """
            class C
            {
                string M() /* header */
            => /* body */ string.Concat(
              "first"
            )  ; // end
            }
            """;

        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(before).GetCompilationUnitRoot();
        MethodDeclarationSyntax node = root.DescendantNodes().OfType<MethodDeclarationSyntax>().Single();
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        // Clause indentation and expression placement belong to the arrow formatter.
        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatExpressionBodyPlacement(options, 1, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(root.ReplaceNode(node, result).ToFullString()).IsEqualTo(after);
        await Assert.That(changed).IsTrue();
    }
}

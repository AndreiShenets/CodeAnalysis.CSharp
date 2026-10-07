using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class ArrowExpressionClauseSyntaxExtensionsTests
{
    [Test]
    public async Task Reformat_introduces_expression_break_without_changing_host_or_expression_interior()
    {
        string before =
            """
            class C
            {
                string M() =>	/* keep */ string.Concat(
              "first"
            )  ; // end
            }
            """;

        string after =
            """
            class C
            {
                string M() =>	/* keep */
                    string.Concat(
              "first"
            )  ; // end
            }
            """;

        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(before).GetCompilationUnitRoot();
        ArrowExpressionClauseSyntax body = root.DescendantNodes().OfType<ArrowExpressionClauseSyntax>().Single();
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (ArrowExpressionClauseSyntax result, bool changed) =
            body.Reformat(options, 2, false, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(root.ReplaceNode(body, result).ToFullString()).IsEqualTo(after);
        await Assert.That(changed).IsTrue();
    }

    [Test]
    public async Task Reformat_joins_leading_arrow_without_changing_expression_interiors_or_host()
    {
        string before =
            """
            class C
            {
                string M()
                    =>

                    string.Concat(
              "first"
            )  ; // end
            }
            """;

        string after =
            """
            class C
            {
                string M()
                    => string.Concat(
              "first"
            )  ; // end
            }
            """;

        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(before).GetCompilationUnitRoot();
        ArrowExpressionClauseSyntax body = root.DescendantNodes().OfType<ArrowExpressionClauseSyntax>().Single();
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (ArrowExpressionClauseSyntax result, bool changed) =
            body.Reformat(options, 2, true, false, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(root.ReplaceNode(body, result).ToFullString()).IsEqualTo(after);
        await Assert.That(changed).IsTrue();
    }

    [Test]
    public async Task ReformatPlacement_changes_only_clause_leading_trivia()
    {
        string before =
            """
            class C
            {
                string M() /* header */

            => /* body */ string.Concat(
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
        ArrowExpressionClauseSyntax body = root.DescendantNodes().OfType<ArrowExpressionClauseSyntax>().Single();
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        // Expression normalization is separate from placing the clause.
        (ArrowExpressionClauseSyntax result, bool changed) =
            body.ReformatPlacement(options, 2, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(root.ReplaceNode(body, result).ToFullString()).IsEqualTo(after);
        await Assert.That(changed).IsTrue();
    }
}

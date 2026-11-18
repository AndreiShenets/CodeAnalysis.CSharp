using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedPattern;

public class WalkerTests
{
    [Test]
    public async Task Separated_content_uses_baseline_plus_one_and_separated_close_paren_uses_parentheses_baseline()
    {
        ParenthesizedPatternSyntax parentheses =
            CSharpSyntaxTree.ParseFirst<ParenthesizedPatternSyntax>(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            not (
                > 0 and < 10
                    )
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(parentheses)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(parentheses.Pattern)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(parentheses.CloseParenToken)).IsEqualTo(3u);
    }
}

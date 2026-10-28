using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class AttributeListSyntaxExtensionsTests
{
    // Verify composes owners; this direct operation establishes that list normalization itself
    // preserves child interiors and produces the same result without its original parent.
    [Test]
    public async Task Reformat_preserves_interiors_and_exterior_trivia_under_equivalent_explicit_inputs()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                class C
                {
                    // list exterior
                    [return /* target
                  exact */ : System.Diagnostics.CodeAnalysis.
                 MaybeNull]
                    string M() => null;
                    int neighbor;
                }
                """
            ).GetCompilationUnitRoot();

        AttributeListSyntax attached = root.DescendantNodes().OfType<AttributeListSyntax>().Single();
        AttributeListSyntax detached =
            SyntaxFactory.AttributeList(attached.Attributes)
                .WithTarget(attached.Target)
                .WithOpenBracketToken(attached.OpenBracketToken)
                .WithCloseBracketToken(attached.CloseBracketToken);

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        (AttributeListSyntax actual, bool changed) =
            attached.Reformat(options, 1, false, SyntaxFactory.LineFeed, CancellationToken.None);

        (AttributeListSyntax isolated, bool isolatedChanged) =
            detached.Reformat(options, 1, false, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(isolatedChanged).IsTrue();
        await Assert.That(actual.ToFullString()).IsEqualTo(isolated.ToFullString());
        await Assert.That(actual.Target!.ToString()).IsEqualTo(attached.Target!.ToString());
        await Assert.That(actual.Attributes[0].ToString()).IsEqualTo(attached.Attributes[0].ToString());
        await Assert.That(actual.GetLeadingTrivia().ToFullString()).IsEqualTo(attached.GetLeadingTrivia().ToFullString());
        await Assert.That(actual.GetTrailingTrivia().ToFullString()).IsEqualTo(attached.GetTrailingTrivia().ToFullString());
    }
}

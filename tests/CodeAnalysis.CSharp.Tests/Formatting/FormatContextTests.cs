using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

public class FormatContextTests
{
    [Test]
    public async Task Width_prediction_is_recomputed_after_a_write_moves_the_line()
    {
        const string Source =
            """
            class C
            {
                void M()
                {
                    N(first, second);
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        BlockSyntax body = root.DescendantNodes().OfType<BlockSyntax>().Single();
        ArgumentListSyntax arguments = root.DescendantNodes().OfType<ArgumentListSyntax>().Single();
        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(30, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        bool before = context.WillBeMultiline(arguments);

        bool moved =
            context.ReformatBoundary(
                body.OpenBraceToken,
                body.Statements[0],
                BoundaryLayout.Structural(6, breakRequired: true)
            );

        bool after = context.WillBeMultiline(arguments);

        await Assert.That(before).IsFalse();
        await Assert.That(moved).IsTrue();
        await Assert.That(after).IsTrue();
    }
}

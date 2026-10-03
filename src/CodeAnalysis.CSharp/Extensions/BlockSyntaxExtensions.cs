using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BlockSyntaxExtensions
{
    extension(BlockSyntax body)
    {
        internal bool HasChildrenOrComments(CancellationToken cancellationToken) =>
            body.ChildNodes().Any()
            || body.OpenBraceToken.AsSyntaxNodeOrToken().HasMultilineTrailingTrivia(cancellationToken)
            || body.CloseBraceToken.AsSyntaxNodeOrToken().HasMultilineLeadingTrivia(cancellationToken);

        internal (BlockSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (_, _, SyntaxTriviaList leadingTrivia, bool changed) =
                body.OpenBraceToken.GetPreviousToken().ReformatBoundaryTrivia(
                    body,
                    options,
                    indentCount,
                    newLineRequired,
                    newLine,
                    cancellationToken
                );

            return changed ? (body.WithLeadingTrivia(leadingTrivia), true) : (body, false);
        }
    }
}

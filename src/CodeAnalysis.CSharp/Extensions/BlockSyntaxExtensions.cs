using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

        internal (BlockSyntax Node, bool Changed) EnsureClosingBraceOnNewLine(
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            // Moving a compact empty body below its host must not expand its braces.
            if (body.Statements.Count == 0
                && body.OpenBraceToken.TrailingTrivia.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                && body.CloseBraceToken.LeadingTrivia.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)))
            {
                return (body, false);
            }

            if (body.CloseBraceToken.IsLeading(cancellationToken))
            {
                return (body, false);
            }

            if (body.CloseBraceToken.HasLeadingTrivia)
            {
                SyntaxTriviaList leadingTrivia =
                    body.CloseBraceToken.LeadingTrivia.EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                return changed
                    ? (body.WithCloseBraceToken(body.CloseBraceToken.WithLeadingTrivia(leadingTrivia)), true)
                    : (body, false);
            }

            if (body.ChildNodes().Any())
            {
                SyntaxNode lastNode = body.ChildNodes().Last();
                SyntaxTriviaList trailingTrivia =
                    lastNode.GetTrailingTrivia().EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                return changed
                    ? (body.ReplaceNode(lastNode, lastNode.WithTrailingTrivia(trailingTrivia)), true)
                    : (body, false);
            }

            SyntaxTriviaList openBraceTrailingTrivia =
                body.OpenBraceToken.TrailingTrivia.EnsureEndsWithEndOfLineTrivia(newLine, out bool openBraceChanged);

            return openBraceChanged
                ? (body.WithOpenBraceToken(body.OpenBraceToken.WithTrailingTrivia(openBraceTrailingTrivia)), true)
                : (body, false);
        }

        internal (BlockSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxTriviaList openBraceLeadingTrivia = default;
            SyntaxTriviaList closeBraceLeadingTrivia = default;
            bool openBraceTriviaChanged = false;
            bool closeBraceTriviaChanged = false;

            if (body.OpenBraceToken.IsLeading(cancellationToken))
            {
                (openBraceLeadingTrivia, openBraceTriviaChanged) =
                    body.OpenBraceToken.ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);
            }

            if (body.CloseBraceToken.IsLeading(cancellationToken))
            {
                // Comments inside the block use statement indentation; the closing brace uses the host baseline.
                (closeBraceLeadingTrivia, closeBraceTriviaChanged) =
                    body.CloseBraceToken.ReformatLeadingTrivia(
                        options,
                        indentCount: indentCount + 1,
                        lastIndentCount: indentCount,
                        newLine,
                        cancellationToken
                    );
            }

            if (!openBraceTriviaChanged && !closeBraceTriviaChanged)
            {
                return (body, false);
            }

            return (
                body.Update(
                    body.OpenBraceToken.WithLeadingTrivia(openBraceLeadingTrivia),
                    body.Statements,
                    body.CloseBraceToken.WithLeadingTrivia(closeBraceLeadingTrivia)
                ),
                true
            );
        }
    }
}

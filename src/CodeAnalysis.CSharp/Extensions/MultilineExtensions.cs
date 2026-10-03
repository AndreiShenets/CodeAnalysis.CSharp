using System;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class IsMultilineExtensions
{
    extension(TextSpan span)
    {
        /// <summary>
        /// Checks if the beginning and the end of the span are not on the same line
        /// </summary>
        internal bool IsMultiline(SyntaxTree syntaxTree, CancellationToken cancellationToken)
        {
            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(span, cancellationToken);

            return lineSpan.StartLinePosition.Line != lineSpan.EndLinePosition.Line;
        }

        /// <summary>
        /// Checks if the beginning and the end of the span are on the same line
        /// </summary>
        internal bool IsSingleLine(SyntaxTree syntaxTree, CancellationToken cancellationToken) =>
            !span.IsMultiline(syntaxTree, cancellationToken);

        /// <summary>
        /// Checks if the beginning and the end of the span are on the same line
        /// </summary>
        internal bool ConnectsOnTheSameLineWith(TextSpan otherSpan, SyntaxTree syntaxTree, CancellationToken cancellationToken)
        {
            FileLinePositionSpan targetLineSpan = syntaxTree.GetLineSpan(span, cancellationToken);
            FileLinePositionSpan otherLineSpan = syntaxTree.GetLineSpan(otherSpan, cancellationToken);

            return targetLineSpan.EndLinePosition.Line == otherLineSpan.StartLinePosition.Line;
        }
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Checks if the beginning and the end of the node.Span are not on the same line
        /// </summary>
        internal bool HasMultilineSpan(CancellationToken cancellationToken)
            => node.Span.IsMultiline(node.SyntaxTree, cancellationToken);

        /// <summary>
        /// Checks if the beginning and the end of the node.Span are not on the same line
        /// </summary>
        internal bool HasSingleLineSpan(CancellationToken cancellationToken)
            => !node.HasMultilineSpan(cancellationToken);

        /// <summary>
        /// Checks if the beginning and the end of the node.FullSpan are not on the same line
        /// </summary>
        internal bool HasMultilineFullSpan(CancellationToken cancellationToken)
        {
            TextSpan fullSpan = node.FullSpan;

            if (node.HasLeadingTrivia)
            {
                fullSpan = GetStartTrimmedLeadingTriviaFullSpan(node, fullSpan);
            }

            if (node.HasTrailingTrivia)
            {
                fullSpan = GetEndTrimmedTrailingTriviaFullSpan(node, fullSpan);
            }

            return fullSpan.IsMultiline(node.SyntaxTree, cancellationToken);
        }

        /// <summary>
        /// Checks if the beginning and the end of the node.FullSpan are on the same line
        /// </summary>
        internal bool HasSingleLineFullSpan(CancellationToken cancellationToken)
            => !node.HasMultilineFullSpan(cancellationToken);
    }

    extension(SyntaxNodeOrToken nodeOrToken)
    {
        /// <summary>
        /// Checks if the beginning and the end of the nodeOrToken leading trivia, excluding leading end of line trivia, are not on the same line.
        /// </summary>
        internal bool HasMultilineLeadingTrivia(CancellationToken cancellationToken)
        {
            SyntaxTree syntaxTree = nodeOrToken.SyntaxTree ?? throw new InvalidOperationException();

            TextSpan fullSpan = nodeOrToken.FullSpan;

            if (nodeOrToken.HasLeadingTrivia)
            {
                fullSpan = GetStartTrimmedLeadingTriviaFullSpan(nodeOrToken, fullSpan);

                return fullSpan.IsMultiline(syntaxTree, cancellationToken);
            }

            return false;
        }

        /// <summary>
        /// Checks if the beginning and the end of the nodeOrToken leading trivia, excluding leading end of line trivia, are not on the same line.
        /// </summary>
        internal bool HasMultilineTrailingTrivia(CancellationToken cancellationToken)
        {
            SyntaxTree syntaxTree = nodeOrToken.SyntaxTree ?? throw new InvalidOperationException();

            TextSpan fullSpan = nodeOrToken.FullSpan;

            if (nodeOrToken.HasLeadingTrivia)
            {
                fullSpan = GetEndTrimmedTrailingTriviaFullSpan(nodeOrToken, fullSpan);

                return fullSpan.IsMultiline(syntaxTree, cancellationToken);
            }

            return false;
        }
    }

#pragma warning disable IDE0051 // False positive not used detection
    private static TextSpan GetStartTrimmedLeadingTriviaFullSpan(SyntaxNodeOrToken nodeOrToken, TextSpan fullSpan)
#pragma warning restore IDE0051
    {
        SyntaxTriviaList leadingTrivia = nodeOrToken.GetLeadingTrivia();
        bool set = false;
        for (int i = 0; i < leadingTrivia.Count; i++)
        {
            SyntaxTrivia trivia = leadingTrivia[i];
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                continue;
            }

            fullSpan = TextSpan.FromBounds(trivia.FullSpan.Start, fullSpan.End);
            set = true;
            break;
        }

        if (!set)
        {
            fullSpan = TextSpan.FromBounds(nodeOrToken.Span.Start, fullSpan.End);
        }

        return fullSpan;
    }

#pragma warning disable IDE0051 // False positive not used detection
    private static TextSpan GetEndTrimmedTrailingTriviaFullSpan(SyntaxNodeOrToken nodeOrToken, TextSpan fullSpan)
#pragma warning restore IDE0051
    {
        SyntaxTriviaList trailingTrivia = nodeOrToken.GetTrailingTrivia();
        bool set = false;
        for (int i = trailingTrivia.Count - 1; i >= 0; i--)
        {
            SyntaxTrivia trivia = trailingTrivia[i];
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                continue;
            }

            fullSpan = TextSpan.FromBounds(fullSpan.Start, trivia.FullSpan.End);
            set = true;
            break;
        }

        if (!set)
        {
            fullSpan = TextSpan.FromBounds(fullSpan.Start, nodeOrToken.Span.End);
        }

        return fullSpan;
    }
}

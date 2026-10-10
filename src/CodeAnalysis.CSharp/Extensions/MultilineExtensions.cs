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
        /// Checks whether the span's start and exclusive end belong to different source lines.
        /// </summary>
        /// <remarks>The caller supplies the tree containing these offsets and chooses whether exterior trivia belongs to the observation.</remarks>
        /// <example><code>
        /// // true for the class declaration's Span:
        /// class C
        /// { }
        /// // false for the class declaration's Span:
        /// class C { }
        /// </code></example>
        internal bool IsMultiline(SyntaxTree syntaxTree, CancellationToken cancellationToken)
        {
            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(span, cancellationToken);

            return lineSpan.StartLinePosition.Line != lineSpan.EndLinePosition.Line;
        }

        /// <summary>
        /// Negates IsMultiline using the same tree and exclusive-end boundary.
        /// </summary>
        internal bool IsSingleLine(SyntaxTree syntaxTree, CancellationToken cancellationToken) =>
            !span.IsMultiline(syntaxTree, cancellationToken);

        /// <summary>
        /// Checks whether this span's end and the other span's start share a source line, regardless of intervening text.
        /// </summary>
        /// <remarks>Neither span must itself be single-line, and they need not be adjacent or ordered. Both offsets must belong to the supplied tree.</remarks>
        /// <example><code>
        /// // true for the class keyword's Span followed by C's Span:
        /// class C { }
        /// // false for the same token spans:
        /// class
        /// C { }
        /// </code></example>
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
        /// Checks whether the node spans multiple physical lines, excluding exterior trivia.
        /// </summary>
        /// <remarks>Line breaks inside comments or literals within the node count just like code-line breaks.</remarks>
        /// <example><code>
        /// // true for class C:
        /// class C
        /// { }
        /// // false for class C, despite its leading comment:
        /// /* first
        ///    second */ class C { }
        /// </code></example>
        internal bool HasMultilineSpan(CancellationToken cancellationToken)
            => node.Span.IsMultiline(node.SyntaxTree, cancellationToken);

        /// <summary>
        /// Negates HasMultilineSpan; exterior trivia is excluded from both checks.
        /// </summary>
        internal bool HasSingleLineSpan(CancellationToken cancellationToken)
            => !node.HasMultilineSpan(cancellationToken);

        /// <summary>
        /// Checks for multiple lines in the full span after trimming consecutive exterior EOL trivia.
        /// </summary>
        /// <remarks>Trimming stops at the first non-EOL trivia, including whitespace; comments and internal line breaks still count.</remarks>
        /// <example><code>
        /// // true for class C because its leading comment spans lines:
        /// /* first
        ///    second */ class C { }
        /// // false for class C, even with a final EOL immediately after }:
        /// class C { }
        /// </code></example>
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
        /// Negates HasMultilineFullSpan, retaining its EOL-only trimming and comment-inclusive boundary.
        /// </summary>
        internal bool HasSingleLineFullSpan(CancellationToken cancellationToken)
            => !node.HasMultilineFullSpan(cancellationToken);
    }

    extension(SyntaxNodeOrToken nodeOrToken)
    {
        /// <summary>
        /// Checks the start-trimmed full span for multiple lines when leading trivia exists.
        /// </summary>
        /// <remarks>
        /// This currently includes the node/token and trailing trivia, not just leading trivia.
        /// Only consecutive initial EOL trivia are trimmed; no leading trivia returns false.
        /// </remarks>
        /// <example>
        /// True for the class in this complete source: one leading space enables the full-span check.
        /// <code>
        ///  class C
        /// { }
        /// </code>
        /// False for the class in this complete source: no leading trivia, despite the multiline body.
        /// <code>
        /// class C
        /// { }
        /// </code></example>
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
        /// Checks the end-trimmed full span for multiple lines when leading trivia exists.
        /// </summary>
        /// <remarks>
        /// This currently gates on HasLeadingTrivia, not HasTrailingTrivia, and includes leading trivia
        /// and the node/token. Only consecutive final EOL trivia are trimmed.
        /// </remarks>
        /// <example>
        /// True for the class in this complete source: leading whitespace enables the check; the body spans lines.
        /// <code>
        ///  class C
        /// { }
        /// </code>
        /// False for the class in this complete source: no leading trivia, even with a multiline trailing comment.
        /// <code>
        /// class C { } /* first
        ///    second */
        /// </code></example>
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

    /// <summary>
    /// Moves the observation start past consecutive leading EOL trivia, leaving the supplied end unchanged.
    /// Whitespace or a comment stops trimming; if no other leading trivia remains, observation starts at the code span.
    /// </summary>
    /// <example>
    /// Given the node's FullSpan and these leading-trivia lists, with escapes showing exact EOLs:
    /// <code>
    /// // Input: EndOfLine("\n"), whitespace("  "), EndOfLine("\n")
    /// // Result: starts at the whitespace; the second EOL remains inside the observed span.
    /// // Input: EndOfLine("\n"), EndOfLine("\n")
    /// // Result: starts at nodeOrToken.Span.Start; both leading EOLs are excluded.
    /// </code>
    /// </example>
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

    /// <summary>
    /// Moves the observation end before consecutive trailing EOL trivia, leaving the supplied start unchanged.
    /// Whitespace or a comment stops trimming; if no other trailing trivia remains, observation ends at the code span.
    /// </summary>
    /// <example>
    /// Given the node's FullSpan and these trailing-trivia lists, with escapes showing exact EOLs:
    /// <code>
    /// // Input: comment("/* note */"), EndOfLine("\r\n")
    /// // Result: ends immediately after the comment; its contents remain observed.
    /// // Input: EndOfLine("\n"), whitespace("  ")
    /// // Result: ends after the whitespace; the EOL remains inside the observed span.
    /// </code>
    /// </example>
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

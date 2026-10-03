using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MaxLineLengthExtensions
{
    extension(SyntaxToken token)
    {
        /// <summary>
        /// Measures the full physical line containing the token's start from current syntax.
        /// </summary>
        internal bool IsMaxLineLengthExceeded(FormattingOptions options, CancellationToken cancellationToken) =>
            MeasureLineWidth(token, backwards: true, default, options.IndentSize, cancellationToken)
            + MeasureLineWidth(token, backwards: false, default, options.IndentSize, cancellationToken)
            > options.MaxLineLength;
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Measures the full line containing an owned token after boundary normalization.
        /// A detached replacement borrows only exterior tokens from its host's current context.
        /// </summary>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxNode contextNode,
            SyntaxToken token,
            CancellationToken cancellationToken
        )
        {
            if (node.Parent is not null)
            {
                return token.IsMaxLineLengthExceeded(options, cancellationToken);
            }

            // Walk the replacement first. Only reaching its edge without a line break permits
            // continuing outside the replaced host; its old interior is never measured.
            SyntaxToken previous = contextNode.GetFirstToken(includeZeroWidth: true).GetPreviousToken(includeZeroWidth: true);
            SyntaxToken next = contextNode.GetLastToken(includeZeroWidth: true).GetNextToken(includeZeroWidth: true);

            return MeasureLineWidth(token, backwards: true, previous, options.IndentSize, cancellationToken)
                + MeasureLineWidth(token, backwards: false, next, options.IndentSize, cancellationToken)
                > options.MaxLineLength;
        }
    }

    private static long MeasureLineWidth(
        SyntaxToken token,
        bool backwards,
        SyntaxToken exteriorToken,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        long width = 0;
        bool first = true;

        while (token.RawKind != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Split at the target token's start: its leading trivia belongs to the backward
            // scan, while its text and trailing trivia belong to the forward scan.
            bool lineEnded =
                backwards
                    ? (!first && AddTriviaWidth(token.TrailingTrivia, true, indentSize, ref width, cancellationToken))
                        || (!first && AddTextWidth(token.Text, true, indentSize, ref width, cancellationToken))
                        || AddTriviaWidth(token.LeadingTrivia, true, indentSize, ref width, cancellationToken)
                    : (!first && AddTriviaWidth(token.LeadingTrivia, false, indentSize, ref width, cancellationToken))
                        || AddTextWidth(token.Text, false, indentSize, ref width, cancellationToken)
                        || AddTriviaWidth(token.TrailingTrivia, false, indentSize, ref width, cancellationToken);

            if (lineEnded)
            {
                break;
            }

            first = false;
            token = backwards ? token.GetPreviousToken(includeZeroWidth: true) : token.GetNextToken(includeZeroWidth: true);

            if (token.RawKind == 0)
            {
                token = exteriorToken;
                exteriorToken = default;
            }
        }

        return width;
    }

    private static bool AddTriviaWidth(
        SyntaxTriviaList triviaList,
        bool backwards,
        uint indentSize,
        ref long width,
        CancellationToken cancellationToken
    )
    {
        for (int offset = 0; offset < triviaList.Count; offset++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SyntaxTrivia trivia = triviaList[backwards ? triviaList.Count - 1 - offset : offset];

            // Inspect individual trivia text because comments, directives and disabled text can
            // contain tabs or embedded line breaks. Never serialize a node or consult source spans.
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                || AddTextWidth(trivia.ToFullString(), backwards, indentSize, ref width, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AddTextWidth(
        string text,
        bool backwards,
        uint indentSize,
        ref long width,
        CancellationToken cancellationToken
    )
    {
        for (int offset = 0; offset < text.Length; offset++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            char character = text[backwards ? text.Length - 1 - offset : offset];

            if (character is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029')
            {
                return true;
            }

            width += character == '\t' ? indentSize : 1;
        }

        return false;
    }
}

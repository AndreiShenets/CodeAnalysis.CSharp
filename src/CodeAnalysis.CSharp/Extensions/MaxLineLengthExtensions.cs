using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MaxLineLengthExtensions
{
    extension(SyntaxNode node)
    {
        /// <summary>
        /// Tests the line containing an owned token's start, bounded by this node's first and last tokens.
        /// Includes their trivia but never neighboring nodes; equality with the limit fits.
        /// </summary>
        /// <remarks>
        /// The target token must belong to this node's snapshot. Attached and detached nodes use the same boundary.
        /// Reads current token text and trivia, including indentation, rather than stale source spans.
        /// Tabs count as IndentSize; other characters count as UTF-16 units. Embedded breaks stop measurement,
        /// so later lines of a multiline token are not checked.
        /// </remarks>
        /// <example><code>
        /// class C { int M() => 0; int field; }
        /// // Scope: method M, target: 0. Measured text: "int M() => 0; " (14 characters).
        /// // max_line_length = 13: true; max_line_length = 14: false.
        /// // The class prefix, following field, and class closing brace are outside the scope.
        /// </code></example>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxToken token,
            CancellationToken cancellationToken
        ) =>
            MeasureLineWidth(token, backwards: true, node.GetFirstToken(includeZeroWidth: true), options.IndentSize, cancellationToken)
            + MeasureLineWidth(token, backwards: false, node.GetLastToken(includeZeroWidth: true), options.IndentSize, cancellationToken)
            > options.MaxLineLength;
    }

    /// <summary>
    /// Measures one side of the target token's start, stopping at the first physical line break or inclusive boundary token.
    /// The backward scan includes its leading trivia; the forward scan includes its text and trailing trivia.
    /// Adding both results measures the line without counting any text twice.
    /// </summary>
    /// <remarks>
    /// Checks the boundary before navigating to another token, so attached nodes cannot leak into neighboring syntax.
    /// </remarks>
    /// <example>
    /// With C as the target token and the class keyword / closing brace as the respective boundaries:
    /// <code>
    /// class C { }
    /// </code>
    /// Backward result: 6 for <c>"class "</c>. Forward result: 5 for <c>"C { }"</c>.
    /// If a preceding token's trailing trivia ends with a newline, the backward scan stops there
    /// instead of counting that token's code on the previous line.
    /// </example>
    private static long MeasureLineWidth(
        SyntaxToken token,
        bool backwards,
        SyntaxToken boundary,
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

            if (lineEnded || token == boundary)
            {
                break;
            }

            first = false;
            token = backwards ? token.GetPreviousToken(includeZeroWidth: true) : token.GetNextToken(includeZeroWidth: true);
        }

        return width;
    }

    /// <summary>
    /// Adds trivia width in scan order until a direct EOL or a line break inside trivia is reached.
    /// Returns true at that break, leaving the remaining trivia unmeasured; false means the whole list was consumed.
    /// </summary>
    /// <remarks>
    /// Backward scans reverse both trivia order and each trivia's text traversal. Comments, directives,
    /// and disabled text contribute width only on the current line; line-break characters add no width.
    /// </remarks>
    /// <example>
    /// Each case starts with width 0 and scans forward; quoted items are individual trivia:
    /// <code>
    /// // Input: whitespace(" "), comment("/* a\nb */"), whitespace("  ")
    /// // Result: true, width = 5 (the space and "/* a"); later text is not measured.
    /// // Input: whitespace(" "), comment("/* a */"), whitespace("  ")
    /// // Result: false, width = 10; all three trivia are measured.
    /// </code>
    /// </example>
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

    /// <summary>
    /// Adds text width from the selected end until a line break, returning true if one is encountered.
    /// Tabs add a fixed <paramref name="indentSize"/>; other characters add one UTF-16 code unit.
    /// </summary>
    /// <remarks>
    /// Stops before CR, LF, NEL, line separator, or paragraph separator. A backward scan measures only
    /// the suffix after the last break; a forward scan measures only the prefix before the first break.
    /// </remarks>
    /// <example>
    /// Each call starts with width 2 and indentSize 4; escapes identify the exact tab and newline:
    /// <code>
    /// // Input: "a\tb\ncd", forward.  Result: true, width = 8 (2 + 1 + 4 + 1).
    /// // Input: "a\tb\ncd", backward. Result: true, width = 4 (2 + 2 for "cd").
    /// // Input: "a\tb", forward.      Result: false, width = 8; no break was encountered.
    /// </code>
    /// </example>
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

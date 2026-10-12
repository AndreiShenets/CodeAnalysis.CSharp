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
        /// Tests the full physical line containing the token's start in the current syntax snapshot.
        /// Scans to line breaks or the available tree edges; equality with the limit fits.
        /// </summary>
        /// <remarks>
        /// Parent-owned placement must precede child width decisions. Measurement reads the resulting
        /// line directly; it neither selects an ancestor scope nor previews missing parent formatting.
        /// Tabs count as IndentSize; other characters count as UTF-16 units. Later lines of multiline
        /// tokens are not checked. A detached snapshot contributes only the text it contains.
        /// </remarks>
        /// <example><code>
        /// delegate void D(int x);
        /// // Target: parameter opener. Full-line width is 23, including the prefix and semicolon.
        /// // max_line_length = 22: true; max_line_length = 23: false.
        /// </code></example>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            MeasureLineWidth(token, backwards: true, default, options.IndentSize, cancellationToken)
            + MeasureLineWidth(token, backwards: false, default, options.IndentSize, cancellationToken)
            > options.MaxLineLength;
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Measures a current replacement's full line, continuing beyond its edges through the original node's
        /// preserved exterior. Current internal breaks stop measurement before any exterior prefix or suffix.
        /// </summary>
        /// <remarks>
        /// The target belongs to node; exteriorContext is the same construct before replacement, with its surrounding
        /// tokens attached. Only text outside that construct is reused, never its stale interior or predicted layout.
        /// The caller must preserve the construct's exterior boundaries. This does not grant exterior edit ownership.
        /// </remarks>
        /// <example><code>
        /// // Original context:
        /// delegate void D(int value); delegate void E();
        /// // Detached current node: delegate void D(int value);
        /// // Target: D's opener; max_line_length = 40: true, including E's preserved suffix.
        /// // After D's parameters expand, its opener line ends at '(' and fits: false.
        /// </code></example>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxToken token,
            SyntaxNode exteriorContext,
            CancellationToken cancellationToken
        ) =>
            MeasureLineWidth(
                token, backwards: true, node.GetFirstToken(includeZeroWidth: true), options.IndentSize,
                cancellationToken, exteriorContext.GetFirstToken(includeZeroWidth: true)
            )
            + MeasureLineWidth(
                token, backwards: false, node.GetLastToken(includeZeroWidth: true), options.IndentSize,
                cancellationToken, exteriorContext.GetLastToken(includeZeroWidth: true)
            )
            > options.MaxLineLength;

        /// <summary>
        /// Tests the line containing the target token's start within the supplied measurement context.
        /// Includes this node's first/last-token trivia; equality with the limit fits.
        /// </summary>
        /// <remarks>
        /// The measurement context can include the prefix and suffix outside a child being rewritten.
        /// Callers select that context separately from edit ownership. The target must belong to its snapshot.
        /// Attached and detached contexts use the same first/last-token boundaries.
        /// Reads current token text and trivia, including indentation, rather than stale source spans.
        /// Tabs count as IndentSize; other characters count as UTF-16 units. Embedded breaks stop measurement,
        /// so later lines of a multiline token are not checked.
        /// </remarks>
        /// <example><code>
        /// class C { int M() => 0; int field; }
        /// // Scope: method M, target: 0. Measured text: "int M() => 0; " (14 characters).
        /// // max_line_length = 13: true; max_line_length = 14: false.
        /// // The class prefix, following field, and class closing brace are outside the scope.
        ///
        /// delegate void D(int x);
        /// // Context: delegate declaration, target: parameter opener. Width is 23, not the list's 7.
        /// // max_line_length = 22: true; max_line_length = 23: false.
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
    /// Measures one side of the target token's start, stopping at a physical line break, an optional
    /// boundary token, or the available tree edge, whichever comes first.
    /// </summary>
    /// <param name="token">The target token whose line is being measured.</param>
    /// <param name="backwards">
    /// True scans toward preceding tokens, starting with the target's leading trivia.
    /// False scans toward following tokens, starting with the target's text and trailing trivia.
    /// </param>
    /// <param name="boundary">
    /// The inclusive terminal token: the scope node's first token for a backward scan, or its last token
    /// for a forward scan. It must be reachable in that direction within the same syntax snapshot.
    /// Its text/trivia contributes up to any line break; without exteriorBoundary, navigation stops there.
    /// A default token leaves measurement bounded only by physical line breaks and tree edges.
    /// </param>
    /// <param name="indentSize">The fixed visual width of each tab.</param>
    /// <param name="cancellationToken">Cancels measurement between tokens and while scanning their text/trivia.</param>
    /// <param name="exteriorBoundary">
    /// Optional corresponding boundary in the original attached context. When the current boundary is reached
    /// without a break, continue with this token's exterior neighbor; do not count the original boundary again.
    /// </param>
    /// <remarks>
    /// The target's text belongs only to the forward scan, even when the target is also the backward boundary.
    /// Adding both results measures the line without counting any text twice. With an explicit boundary and no
    /// exteriorBoundary, code beyond the boundary is excluded even when it shares the same physical line.
    /// </remarks>
    /// <example>
    /// Scope: method M. Target: 0. Both scans reach their boundary without an intervening newline:
    /// <code>
    /// class C { int M() => 0; int field; }
    /// </code>
    /// Backward boundary: method's int keyword. Result: 11 for <c>"int M() =&gt; "</c>.
    /// Forward boundary: method's semicolon. Result: 3 for <c>"0; "</c>, including its trailing space.
    /// The class prefix, following field, and class closing brace are not measured.
    /// </example>
    /// <example>
    /// Same scope, target, and boundary tokens; the backward scan now encounters a newline first:
    /// <code>
    /// class C
    /// {
    ///     int M() =&gt;
    ///         0;
    /// }
    /// </code>
    /// Backward result: 8 for the indentation; scanning stops before reaching the int boundary.
    /// Forward result: 2 for <c>"0;"</c>. Neither scan counts the newline itself.
    /// </example>
    private static long MeasureLineWidth(
        SyntaxToken token,
        bool backwards,
        SyntaxToken boundary,
        uint indentSize,
        CancellationToken cancellationToken,
        SyntaxToken exteriorBoundary = default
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

            if (token == boundary)
            {
                if (exteriorBoundary.RawKind == 0)
                {
                    break;
                }

                // The replacement supplied this boundary's current text and trivia already.
                // Resume outside its original counterpart, retaining only preserved exterior text.
                token = exteriorBoundary;
                boundary = default;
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
                || AddTextWidth(trivia.ToFullString(), backwards, indentSize, ref width, cancellationToken)
            )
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

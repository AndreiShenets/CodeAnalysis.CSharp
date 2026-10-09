using System.Collections.Generic;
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
        /// Tests the full physical line containing the token's start, including surrounding code and trivia; equality with the limit fits.
        /// </summary>
        /// <remarks>
        /// Reads current syntax rather than stale source spans; callers supply completed boundary replacements
        /// when siblings have already changed. These substitute text/trivia while navigation follows original token links.
        /// Tabs count as IndentSize; other characters count as UTF-16 units. Embedded breaks stop measurement,
        /// so later lines of a multiline token are not checked.
        /// </remarks>
        /// <example><code>
        /// // Entire source; target is the identifier C, with no boundary substitutions:
        /// class C { }
        /// // Width is 11, including text before and after C.
        /// // max_line_length = 10: true; max_line_length = 11: false (equality fits).
        /// </code></example>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            CancellationToken cancellationToken,
            IReadOnlyDictionary<SyntaxToken, SyntaxToken>? completedBoundaries = null
        ) =>
            MeasureLineWidth(token, backwards: true, default, options.IndentSize, cancellationToken, completedBoundaries)
            + MeasureLineWidth(token, backwards: false, default, options.IndentSize, cancellationToken, completedBoundaries)
            > options.MaxLineLength;
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Measures the full line containing an owned token after boundary normalization.
        /// A detached replacement borrows only exterior tokens from its host's current context.
        /// </summary>
        /// <remarks>
        /// The old host interior is skipped. Exterior scanning continues only if the replacement edge has no line break.
        /// Attached nodes use the token overload; completed boundaries substitute text/trivia without changing navigation.
        /// Tabs count as IndentSize.
        /// </remarks>
        /// <example><code>
        /// // Context source (contextNode is the variable declaration "int x"):
        /// int x;
        /// // Detached replacement node: "int longer"; target token: longer.
        /// // The exterior semicolon is borrowed, giving the measured line:
        /// int longer;
        /// // max_line_length = 10: true; max_line_length = 11: false.
        /// // The old "int x" interior is not counted; completedBoundaries is null.
        /// </code></example>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxNode contextNode,
            SyntaxToken token,
            CancellationToken cancellationToken,
            IReadOnlyDictionary<SyntaxToken, SyntaxToken>? completedBoundaries = null
        )
        {
            if (node.Parent is not null)
            {
                return token.IsMaxLineLengthExceeded(options, cancellationToken, completedBoundaries);
            }

            // Walk the replacement first. Only reaching its edge without a line break permits
            // continuing outside the replaced host; its old interior is never measured.
            SyntaxToken previous = contextNode.GetFirstToken(includeZeroWidth: true).GetPreviousToken(includeZeroWidth: true);
            SyntaxToken next = contextNode.GetLastToken(includeZeroWidth: true).GetNextToken(includeZeroWidth: true);

            return MeasureLineWidth(token, backwards: true, previous, options.IndentSize, cancellationToken, completedBoundaries)
                + MeasureLineWidth(token, backwards: false, next, options.IndentSize, cancellationToken, completedBoundaries)
                > options.MaxLineLength;
        }
    }

    /// <summary>
    /// Measures one side of the target token's start, stopping at the first physical line break or end of syntax.
    /// The backward scan includes its leading trivia; the forward scan includes its text and trailing trivia.
    /// Adding both results measures the line without counting any text twice.
    /// </summary>
    /// <remarks>
    /// Completed boundary replacements supply text while original tokens supply navigation.
    /// If the scan exhausts replacement syntax before finding a break, it continues once at
    /// <paramref name="exteriorToken"/> to include the host's surviving prefix or suffix.
    /// </remarks>
    /// <example>
    /// With C as the target token, no replacements, and no exterior token:
    /// <code>
    /// class C { }
    /// </code>
    /// Backward result: 6 for <c>"class "</c>. Forward result: 5 for <c>"C { }"</c>.
    /// If a preceding sibling's replacement trivia ends with a newline, the backward scan stops there
    /// instead of counting the sibling's code on the previous line.
    /// </example>
    private static long MeasureLineWidth(
        SyntaxToken token,
        bool backwards,
        SyntaxToken exteriorToken,
        uint indentSize,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<SyntaxToken, SyntaxToken>? completedBoundaries
    )
    {
        long width = 0;
        bool first = true;

        while (token.RawKind != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Read completed sibling trivia while following the original token links: replacement
            // tokens may be detached, but the surrounding prefix/suffix still belongs to this line.
            SyntaxToken current =
                completedBoundaries is not null && completedBoundaries.TryGetValue(token, out SyntaxToken replacement)
                    ? replacement
                    : token;

            // Split at the target token's start: its leading trivia belongs to the backward
            // scan, while its text and trailing trivia belong to the forward scan.
            bool lineEnded =
                backwards
                    ? (!first && AddTriviaWidth(current.TrailingTrivia, true, indentSize, ref width, cancellationToken))
                        || (!first && AddTextWidth(current.Text, true, indentSize, ref width, cancellationToken))
                        || AddTriviaWidth(current.LeadingTrivia, true, indentSize, ref width, cancellationToken)
                    : (!first && AddTriviaWidth(current.LeadingTrivia, false, indentSize, ref width, cancellationToken))
                        || AddTextWidth(current.Text, false, indentSize, ref width, cancellationToken)
                        || AddTriviaWidth(current.TrailingTrivia, false, indentSize, ref width, cancellationToken);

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

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MaxLineLengthExtensions
{
    extension(SyntaxToken token)
    {
        /// <summary>
        /// Tests the syntax width of an inclusive token range, on its first physical line, against a supplied limit.
        /// Excludes the first token's leading trivia and the last token's trailing trivia; equality fits.
        /// </summary>
        /// <remarks>
        /// Both tokens must belong to the same snapshot, with the last token reachable from the first.
        /// Reads current token text and interior trivia; a whitespace-only gap between tokens counts at the width
        /// inline spacing will set. Tabs count as IndentSize; other characters count as UTF-16 units. A physical
        /// line break stops measurement before the end of the range.
        /// </remarks>
        /// <example><code>
        ///     enum E { A, B, C, D } // choices
        /// // Range: enum keyword through closing brace. Length: 21, excluding indentation and comment.
        /// // limit = 20: true; limit = 21: false.
        /// </code></example>
        internal bool IsSyntaxWidthExceeded(
            SyntaxToken last,
            uint limit,
            uint indentSize,
            CancellationToken cancellationToken
        ) =>
            MeasureLineWidth(token, backwards: false, last, indentSize, includeBoundaryTrivia: false, cancellationToken)
            > limit;

        /// <summary>
        /// Returns the syntax width of an inclusive token range on its first physical line, measured as
        /// <see cref="IsSyntaxWidthExceeded"/> measures it.
        /// </summary>
        /// <example><c>if ("""</c> through the raw string: 7, its first line only.</example>
        internal long GetSyntaxWidth(SyntaxToken last, uint indentSize, CancellationToken cancellationToken) =>
            MeasureLineWidth(token, backwards: false, last, indentSize, includeBoundaryTrivia: false, cancellationToken);

        /// <summary>
        /// Tests the syntax width an inclusive token range will have once its whitespace-only breaks join: each
        /// whitespace gap, including one that crosses lines, counts at the separator inline spacing will set, or
        /// one space when the gap's owner keeps it. Other gaps count their text without line breaks. Excludes the
        /// first token's leading trivia and the last token's trailing trivia; equality fits.
        /// </summary>
        /// <remarks>Use it only when the caller knows the range's breaks will join.</remarks>
        /// <example><code>
        /// [1, 2, ..
        ///     var rest]
        /// // Range: [ through ]. Joined width: 19 for "[1, 2, .. var rest]".
        /// </code></example>
        internal bool IsJoinedSyntaxWidthExceeded(
            SyntaxToken last,
            uint limit,
            uint indentSize,
            CancellationToken cancellationToken
        ) =>
            GetJoinedSyntaxWidth(token, last, limit, indentSize, cancellationToken) > limit;

        /// <summary>
        /// Tests the full line an inclusive token range will occupy once its whitespace-only breaks join: the text
        /// before the first token on its line, the range measured as <see cref="IsJoinedSyntaxWidthExceeded"/>
        /// measures it, and the text after the last token on its line. Equality fits.
        /// </summary>
        /// <remarks>Use it only when the caller knows the range's breaks will join, such as for a value that will
        /// not be multiline.</remarks>
        /// <example><code>
        ///         bool a = o is int
        ///                       k;
        /// // Range: = through k. Joined line: "        bool a = o is int k;", 27 columns.
        /// // max_line_length = 26: true; max_line_length = 27: false.
        /// </code></example>
        internal bool IsJoinedMaxLineLengthExceeded(
            SyntaxToken last,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            long lastTextWidth = 0;
            _ = AddTextWidth(last.Text, backwards: false, options.IndentSize, ref lastTextWidth, cancellationToken);

            return MeasureLineWidth(token, backwards: true, default, options.IndentSize, cancellationToken)
                + GetJoinedSyntaxWidth(token, last, long.MaxValue, options.IndentSize, cancellationToken)
                + MeasureLineWidth(last, backwards: false, default, options.IndentSize, cancellationToken)
                - lastTextWidth
                > options.MaxLineLength;
        }

        /// <summary>
        /// Tests the line from its start through <paramref name="last"/>, inclusive, once the whitespace-only breaks
        /// from this token through <paramref name="last"/> join, measured as
        /// <see cref="IsJoinedSyntaxWidthExceeded"/> measures them. Text after <paramref name="last"/> does not count;
        /// equality fits.
        /// </summary>
        /// <remarks>Use it only when the caller knows the range's breaks will join.</remarks>
        /// <example><code>
        ///         (int First, System.
        ///             Int32 Second) t = default;
        /// // From ( through =: "        (int First, System.Int32 Second) t =", 46 columns.
        /// // max_line_length = 45: true; max_line_length = 46: false.
        /// </code></example>
        internal bool IsJoinedPrefixMaxLineLengthExceeded(
            SyntaxToken last,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            MeasureLineWidth(token, backwards: true, default, options.IndentSize, cancellationToken)
            + GetJoinedSyntaxWidth(token, last, long.MaxValue, options.IndentSize, cancellationToken)
            > options.MaxLineLength;

        /// <summary>
        /// Tests the full physical line containing the token's start in the current syntax snapshot.
        /// Scans to line breaks or the available tree edges; equality with the limit fits.
        /// </summary>
        /// <remarks>
        /// Parent-owned placement must precede child width decisions. Measurement reads the resulting
        /// line directly; it neither selects an ancestor scope nor previews missing parent formatting.
        /// A whitespace-only gap between tokens counts at the width inline spacing will set. Tabs count as
        /// IndentSize; other characters count as UTF-16 units. Later lines of multiline tokens are not checked.
        /// A detached snapshot contributes only the text it contains.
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

    extension(SyntaxToken token)
    {
        /// <summary>
        /// Selects the token range to measure as joined for the line holding this token, when
        /// <paramref name="joiningPart"/>, whose breaks will join, shares that line: from the earlier of this token
        /// and the part's first token through the later of this token and the part's last token. Returns
        /// <see langword="null"/> when the part does not share the line.
        /// </summary>
        /// <example><code><![CDATA[
        /// System.
        ///     Int32 Second
        /// // Token Second, part System. / Int32: System through Second.
        /// // Token Second, part on an earlier separate line: null.
        /// ]]></code></example>
        internal (SyntaxToken First, SyntaxToken Last)? GetJoinedPartLineRange(
            SyntaxNode joiningPart,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken partFirst = joiningPart.GetFirstToken();
            SyntaxToken partLast = joiningPart.GetLastToken();

            return token.SpanStart < partFirst.SpanStart
                ? token.Span.ConnectsOnTheSameLineWith(partFirst.Span, joiningPart.SyntaxTree, cancellationToken)
                    ? (token, partLast)
                    : null
                : token.SpanStart <= partLast.SpanStart
                    ? (partFirst, partLast)
                    : partLast.Span.ConnectsOnTheSameLineWith(token.Span, joiningPart.SyntaxTree, cancellationToken)
                        ? (partFirst, token)
                        : null;
        }
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Tests the syntax width of this node's tokens on the target's physical line against a supplied limit.
        /// Selects the first and last node tokens starting on that line, then measures that range with the token-range
        /// syntax width test: indentation, the first token's leading trivia and the last token's trailing trivia are
        /// excluded; inline trivia between them counts. Equality fits.
        /// </summary>
        /// <example><code>
        /// class C
        ///     : IFirst, ISecond // explanation
        /// { }
        /// </code>
        /// Targeting the colon measures <c>": IFirst, ISecond"</c>, 17 units; the indentation and comment do not count.
        /// limit = 16: true; limit = 17: false.
        /// </example>
        internal bool IsSyntaxLineWidthExceeded(
            SyntaxToken target,
            uint limit,
            uint indentSize,
            CancellationToken cancellationToken
        )
        {
            TextLine line = node.SyntaxTree.GetText(cancellationToken).Lines.GetLineFromPosition(target.SpanStart);
            SyntaxToken first = target;
            SyntaxToken last = target;

            for (
                SyntaxToken previous = first.GetPreviousToken();
                previous.RawKind != 0 && previous.SpanStart >= node.SpanStart && previous.SpanStart >= line.Start;
                previous = previous.GetPreviousToken()
            )
            {
                first = previous;
            }

            for (
                SyntaxToken next = last.GetNextToken();
                next.RawKind != 0 && next.Span.End <= node.Span.End && next.SpanStart < line.End;
                next = next.GetNextToken()
            )
            {
                last = next;
            }

            return first.IsSyntaxWidthExceeded(last, limit, indentSize, cancellationToken);
        }

        /// <summary>
        /// Tests the syntax width this node's tokens will have on the line formed once whitespace-only breaks between
        /// <paramref name="first"/> and <paramref name="last"/> join, against <paramref name="limit"/>. Selects the
        /// first node token on <paramref name="first"/>'s line through the last node token on <paramref name="last"/>'s
        /// line; equality fits.
        /// </summary>
        /// <example><code><![CDATA[
        /// class C
        /// {
        ///     void N<T>() where T : Base
        ///         <int>, new() { }
        /// }
        /// // Targeting "where" through ")": measures "void N<T>() where T : Base<int>, new() { }" (42 units).
        /// ]]></code></example>
        internal bool IsJoinedSyntaxLineWidthExceeded(
            SyntaxToken first,
            SyntaxToken last,
            uint limit,
            uint indentSize,
            CancellationToken cancellationToken
        )
        {
            TextLineCollection lines = node.SyntaxTree.GetText(cancellationToken).Lines;
            TextLine firstLine = lines.GetLineFromPosition(first.SpanStart);
            TextLine lastLine = lines.GetLineFromPosition(last.SpanStart);
            SyntaxToken lineFirst = first;
            SyntaxToken lineLast = last;

            for (
                SyntaxToken previous = lineFirst.GetPreviousToken();
                previous.RawKind != 0 && previous.SpanStart >= node.SpanStart && previous.SpanStart >= firstLine.Start;
                previous = previous.GetPreviousToken()
            )
            {
                lineFirst = previous;
            }

            for (
                SyntaxToken next = lineLast.GetNextToken();
                next.RawKind != 0 && next.Span.End <= node.Span.End && next.SpanStart < lastLine.End;
                next = next.GetNextToken()
            )
            {
                lineLast = next;
            }

            return lineFirst.IsJoinedSyntaxWidthExceeded(lineLast, limit, indentSize, cancellationToken);
        }

        /// <summary>
        /// Tests the full line this node will occupy once whitespace-only breaks between <paramref name="first"/> and
        /// <paramref name="last"/> join, bounded to this node's first/last tokens and including their trivia.
        /// Equality fits.
        /// </summary>
        /// <example><code><![CDATA[
        ///     void N<T>() where T : Base
        ///         <int>, new() { }
        /// // Targeting "where" through ")": measures "    void N<T>() where T : Base<int>, new() { }" (46 columns).
        /// ]]></code></example>
        internal bool IsJoinedMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxToken first,
            SyntaxToken last,
            CancellationToken cancellationToken
        )
        {
            long lastTextWidth = 0;
            _ = AddTextWidth(last.Text, backwards: false, options.IndentSize, ref lastTextWidth, cancellationToken);

            return MeasureLineWidth(
                    first,
                    backwards: true,
                    node.GetFirstToken(includeZeroWidth: true),
                    options.IndentSize,
                    cancellationToken
                )
                + GetJoinedSyntaxWidth(first, last, long.MaxValue, options.IndentSize, cancellationToken)
                + MeasureLineWidth(
                    last,
                    backwards: false,
                    node.GetLastToken(includeZeroWidth: true),
                    options.IndentSize,
                    includeBoundaryTrivia: true,
                    cancellationToken
                )
                - lastTextWidth
                > options.MaxLineLength;
        }

        /// <inheritdoc cref="extension(SyntaxNode).IsMaxLineLengthExceeded(FormattingOptions, SyntaxToken, SyntaxToken, CancellationToken)"/>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxToken token,
            CancellationToken cancellationToken
        ) =>
            node.IsMaxLineLengthExceeded(options, token, default(SyntaxToken), cancellationToken);

        /// <summary>
        /// Tests the line holding <paramref name="token"/> with <paramref name="joiningPart"/>, whose breaks will
        /// join, measured as one line. Returns <see langword="null"/> when the part does not share that line, so the
        /// caller keeps its ordinary measurement. Equality fits.
        /// </summary>
        /// <example>At max_line_length = 40:
        /// <code><![CDATA[
        ///     public static implicit operator int
        ///         [](C c) => [];
        /// // Target: int, joining part: int / []. Measures "    public static implicit operator int[](C c) => [];"
        /// // (51 columns): true.
        /// ]]></code></example>
        internal bool? IsJoinedPartLineExceeded(
            FormattingOptions options,
            SyntaxToken token,
            SyntaxNode joiningPart,
            CancellationToken cancellationToken
        )
        {
            return token.GetJoinedPartLineRange(joiningPart, cancellationToken) is { } joined
                ? node.IsJoinedMaxLineLengthExceeded(options, joined.First, joined.Last, cancellationToken)
                : null;
        }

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
        /// A non-default terminal token ends measurement inclusively and excludes its trailing trivia;
        /// it must be reachable from the target in the same snapshot. A default token selects the node's end
        /// and includes its trailing trivia.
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
            SyntaxToken last,
            CancellationToken cancellationToken,
            bool includeRetainedBoundaryTrivia = false
        ) =>
            MeasureLineWidth(token, backwards: true, node.GetFirstToken(includeZeroWidth: true), options.IndentSize, cancellationToken)
            + MeasureLineWidth(
                token,
                backwards: false,
                last.RawKind == 0 ? node.GetLastToken(includeZeroWidth: true) : last,
                options.IndentSize,
                includeBoundaryTrivia: last.RawKind == 0,
                cancellationToken
            )
            + (
                includeRetainedBoundaryTrivia && last.RawKind != 0
                    ? GetRetainedBoundaryTriviaWidth(last, options.IndentSize, cancellationToken)
                    : 0
            )
            > options.MaxLineLength;

        /// <inheritdoc cref="extension(SyntaxNode).IsMaxLineLengthExceeded(FormattingOptions, SyntaxToken, uint, SyntaxToken, CancellationToken)"/>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxToken token,
            uint lineIndentCount,
            CancellationToken cancellationToken
        ) =>
            node.IsMaxLineLengthExceeded(
                options,
                token,
                lineIndentCount,
                default(SyntaxToken),
                cancellationToken
            );

        /// <summary>
        /// Tests the current scoped line from its leading token, adding the supplied structural indentation.
        /// Preserves all code and interior spacing; does not rewrite syntax or normalize child interiors.
        /// </summary>
        /// <remarks>
        /// The target token must belong to this node's snapshot, and its physical line must start within
        /// the node's FullSpan. The caller supplies the indentation that will be applied to that leading line.
        /// Token navigation uses IsLeading to find the first code token on that same physical line.
        /// Without a leading code token, current-layout measurement protects comment/literal contents.
        /// A non-default terminal token bounds the measured prefix inclusively, excluding its trailing trivia.
        /// It must belong to the same snapshot and be reachable from the target on that line.
        /// A default terminal token continues measurement to this node's end or the next line break.
        /// </remarks>
        /// <example>At lineIndentCount = 2, four-space indentation and max_line_length = 25:
        /// <code>
        /// class C
        /// {
        ///     public ref
        ///                         int GetValue()
        ///     {
        ///         throw new System.Exception();
        ///     }
        /// }
        /// </code>
        /// The name line measures 22 characters rather than 38: false at limit 25, true at limit 21.
        /// Syntax is unchanged.
        /// </example>
        /// <example>At lineIndentCount = 0, measuring through the parameter opener:
        /// <code><![CDATA[
        /// public partial class C<T>(int first, int second);
        /// ]]></code>
        /// The retained prefix is 26 columns: false at limit 26, true at limit 25.
        /// Parameter contents and the terminal token's trailing trivia do not contribute.</example>
        internal bool IsMaxLineLengthExceeded(
            FormattingOptions options,
            SyntaxToken token,
            uint lineIndentCount,
            SyntaxToken last,
            CancellationToken cancellationToken,
            bool includeRetainedBoundaryTrivia = false
        )
        {
            bool boundedPrefix = last.RawKind != 0;

            if (!boundedPrefix)
            {
                last = node.GetLastToken(includeZeroWidth: true);
            }

            SyntaxToken first = token;

            while (!first.IsLeading(cancellationToken))
            {
                SyntaxToken previous = first.GetPreviousToken(includeZeroWidth: true);

                if (previous.RawKind == 0
                    || TextSpan.FromBounds(previous.SpanStart, token.SpanStart).IsMultiline(node.SyntaxTree, cancellationToken)
                )
                {
                    return node.IsMaxLineLengthExceeded(
                        options,
                        token,
                        boundedPrefix ? last : default,
                        cancellationToken,
                        includeRetainedBoundaryTrivia
                    );
                }

                first = previous;
            }

            return (long)lineIndentCount * options.IndentSize
                + MeasureLineWidth(
                    first,
                    backwards: false,
                    last,
                    options.IndentSize,
                    includeBoundaryTrivia: !boundedPrefix,
                    cancellationToken
                )
                + (
                    includeRetainedBoundaryTrivia && boundedPrefix
                        ? GetRetainedBoundaryTriviaWidth(last, options.IndentSize, cancellationToken)
                        : 0
                )
                > options.MaxLineLength;
        }
    }

    /// <summary>
    /// Returns the width of inline boundary trivia that remains on <paramref name="token"/>'s line when a break is
    /// inserted after it: trivia in the gap to the next token up to the last non-whitespace trivia before any line
    /// break, stopping at an embedded break. Pure whitespace returns 0.
    /// </summary>
    /// <example>For <c>= /* note */ 1234567890</c> at <c>=</c>: 11, for <c>" /* note */"</c>. For <c>= 1</c>: 0.</example>
    private static long GetRetainedBoundaryTriviaWidth(
        SyntaxToken token,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        SyntaxToken next = token.GetNextToken(includeZeroWidth: true);
        List<SyntaxTrivia> gap = [];

        foreach (SyntaxTrivia trivia in token.TrailingTrivia)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                break;
            }

            gap.Add(trivia);
        }

        if (next.RawKind != 0 && !token.TrailingTrivia.Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia)))
        {
            foreach (SyntaxTrivia trivia in next.LeadingTrivia)
            {
                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    break;
                }

                gap.Add(trivia);
            }
        }

        int lastNonWhitespace = gap.Count - 1;

        while (lastNonWhitespace >= 0 && gap[lastNonWhitespace].IsKind(SyntaxKind.WhitespaceTrivia))
        {
            lastNonWhitespace--;
        }

        if (lastNonWhitespace < 0)
        {
            return 0;
        }

        long width = 0;

        for (int index = 0; index <= lastNonWhitespace; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (AddTextWidth(gap[index].ToFullString(), backwards: false, indentSize, ref width, cancellationToken))
            {
                break;
            }
        }

        return width;
    }

    /// <summary>
    /// Returns the syntax width of an inclusive token range once its whitespace-only breaks join, stopping early
    /// once the width exceeds <paramref name="stopAfter"/>.
    /// </summary>
    /// <example><c>[1, 2, ..</c> / <c>var rest]</c>: 19, for <c>"[1, 2, .. var rest]"</c>.</example>
    private static long GetJoinedSyntaxWidth(
        SyntaxToken first,
        SyntaxToken last,
        long stopAfter,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        long width = 0;

        for (SyntaxToken current = first; current.RawKind != 0;)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _ = AddTextWidth(current.Text, backwards: false, indentSize, ref width, cancellationToken);

            if (current == last || width > stopAfter)
            {
                break;
            }

            SyntaxToken next = current.GetNextToken(includeZeroWidth: true);

            width += current.JoinedGapWidth(next, indentSize);
            current = next;
        }

        return width;
    }

    /// <inheritdoc cref="MeasureLineWidth(SyntaxToken, bool, SyntaxToken, uint, bool, CancellationToken)"/>
    private static long MeasureLineWidth(
        SyntaxToken token,
        bool backwards,
        SyntaxToken boundary,
        uint indentSize,
        CancellationToken cancellationToken
    ) =>
        MeasureLineWidth(token, backwards, boundary, indentSize, includeBoundaryTrivia: true, cancellationToken);

    /// <summary>
    /// Measures one side of the target token's start, stopping at a physical line break, an optional
    /// boundary token, or the available tree edge, whichever comes first. A whitespace-only gap between two
    /// measured tokens counts at the width inline spacing will set, so a parent measures its line as its
    /// children's spacing will leave it.
    /// </summary>
    /// <param name="token">The target token whose line is being measured.</param>
    /// <param name="backwards">
    /// True scans toward preceding tokens, starting with the target's leading trivia.
    /// False scans toward following tokens, starting with the target's text and trailing trivia.
    /// </param>
    /// <param name="boundary">
    /// The inclusive terminal token: the scope node's first token for a backward scan, or its last token
    /// for a forward scan. It must be reachable in that direction within the same syntax snapshot.
    /// Its text/trivia contributes up to any line break; navigation never proceeds beyond it.
    /// A default token leaves measurement bounded only by physical line breaks and tree edges.
    /// </param>
    /// <param name="indentSize">The fixed visual width of each tab.</param>
    /// <param name="includeBoundaryTrivia">
    /// Whether to include the terminal token's exterior trivia: leading for a backward scan, trailing for a forward scan.
    /// </param>
    /// <param name="cancellationToken">Cancels measurement between tokens and while scanning their text/trivia.</param>
    /// <remarks>
    /// The target's text belongs only to the forward scan, even when the target is also the backward boundary.
    /// Adding both results measures the line without counting any text twice. With an explicit boundary,
    /// code beyond the boundary is excluded even when it shares the same physical line.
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
        bool includeBoundaryTrivia,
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
                        || ((includeBoundaryTrivia || token != boundary)
                            && AddTriviaWidth(token.LeadingTrivia, true, indentSize, ref width, cancellationToken))
                    : (!first && AddTriviaWidth(token.LeadingTrivia, false, indentSize, ref width, cancellationToken))
                        || AddTextWidth(token.Text, false, indentSize, ref width, cancellationToken)
                        || ((includeBoundaryTrivia || token != boundary)
                            && AddTriviaWidth(token.TrailingTrivia, false, indentSize, ref width, cancellationToken));

            if (lineEnded || token == boundary)
            {
                break;
            }

            first = false;

            SyntaxToken next =
                backwards
                    ? token.GetPreviousToken(includeZeroWidth: true)
                    : token.GetNextToken(includeZeroWidth: true);

            // Both sides of this gap count in full, so it can take the width inline spacing will give it.
            if (next.RawKind != 0)
            {
                width +=
                    backwards
                        ? next.InlineSpacingWidthChange(token, indentSize, cancellationToken)
                        : token.InlineSpacingWidthChange(next, indentSize, cancellationToken);
            }

            token = next;
        }

        return width;
    }

    /// <summary>
    /// Returns a gap's width once a whitespace-only break in it joins: the separator inline spacing will set, or
    /// one space when the owner keeps the gap. A gap holding other trivia counts its text without line breaks, each
    /// tab at <paramref name="indentSize"/>.
    /// </summary>
    /// <example><c>..⏎    var</c> in a slice: 1. <c>[⏎    1</c> in a list: 0. <c>, /*⇥*/1</c> with indent size 4:
    /// 8 for <c> /*⇥*/</c>.</example>
    private static long JoinedGapWidth(this SyntaxToken left, SyntaxToken right, uint indentSize)
    {
        IEnumerable<SyntaxTrivia> gap = left.TrailingTrivia.Concat(right.LeadingTrivia);

        if (gap.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia)))
        {
            return left.PredictInlineSeparator(right) is InlineSeparator.None ? 0 : 1;
        }

        long width = 0;

        foreach (SyntaxTrivia trivia in gap.Where(static trivia => !trivia.IsKind(SyntaxKind.EndOfLineTrivia)))
        {
            foreach (char character in trivia.ToFullString())
            {
                width += character switch
                {
                    '\r' or '\n' or '\u0085' or '\u2028' or '\u2029' => 0,
                    '\t' => indentSize,
                    _ => 1
                };
            }
        }

        return width;
    }

    /// <summary>
    /// Returns how much a gap's width changes once inline spacing sets it: the owner's separator width minus the
    /// current whitespace width. A gap holding anything but whitespace, or one whose owner keeps it, changes by 0.
    /// </summary>
    /// <example>With indentSize 4:
    /// <code>
    /// // "int     x": the parameter owner sets one space, change = 1 - 5 = -4.
    /// // "(	)" in M(	): the parameter list sets none, change = 0 - 4 = -4.
    /// // "a+b": the binary owner sets one space on each side, change = +1 per gap.
    /// // "a /* keep */ + b": unchanged, change = 0.
    /// </code></example>
    private static long InlineSpacingWidthChange(
        this SyntaxToken left,
        SyntaxToken right,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        long current = 0;

        foreach (SyntaxTrivia trivia in left.TrailingTrivia.Concat(right.LeadingTrivia))
        {
            if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                return 0;
            }

            _ = AddTextWidth(trivia.ToFullString(), backwards: false, indentSize, ref current, cancellationToken);
        }

        return left.PredictInlineSeparator(right) switch
        {
            InlineSeparator.Space => 1 - current,
            InlineSeparator.None => -current,
            _ => 0
        };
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

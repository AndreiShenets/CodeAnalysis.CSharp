using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BaseListSyntaxExtensions
{
    extension(BaseListSyntax node)
    {
        /// <summary>
        /// Normalizes owned boundaries before width measurement. Chops more than two direct entries,
        /// a local span longer than 50 characters, authored multiline lists, or a remaining overlong compact pair.
        /// Walker queries supply the list's current start, contextual leading placement, and normalized line width.
        /// Width measurement retains available parent-owned text such as a record's semicolon. Separated entries use
        /// the colon line's baseline + 1 for both colon positions.
        /// Exterior boundaries and entry interiors remain unchanged.
        /// </summary>
        /// <example>At list baseline 1 with a leading colon and default options:
        /// <code>
        /// // Before:
        /// interface I
        ///     : System.Collections.ICollection, System.ICloneable
        /// { }
        /// // After:
        /// interface I
        ///     : System.Collections.ICollection,
        ///         System.ICloneable
        /// { }
        /// // Before and after (unchanged: the local span is exactly 50 characters):
        /// interface J
        ///     : System.Collections.IList, System.IEquatable&lt;int&gt;
        /// { }
        /// </code></example>
        internal (BaseListSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint continuationIndentCount = indentationWalker.GetIndentCount(node) + 1;
            bool leadingColon = indentationWalker.IsLeading(node);

            // Read on the registered node, without a maximum width: a break an entry's owner will join does not keep
            // the list multiline.
            bool staysMultiline =
                node.StaysMultiline(new FormattingOptions(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding), indentationWalker, cancellationToken);

            (BaseListSyntax normalized, bool changed) =
                node.Normalize(options, continuationIndentCount, leadingColon, false, newLine, cancellationToken, staysMultiline);

            if (normalized.Types.Count < 2
                || (staysMultiline && normalized.Span.IsMultiline(normalized.SyntaxTree, cancellationToken))
                || !(
                    indentationWalker.IsMaxLineLengthExceeded(node, normalized, options)
                    // Breaks that stay are caught above, so a list that still spans lines measures as joined.
                    || (
                        normalized.HasMultilineSpan(cancellationToken)
                        && indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            normalized,
                            normalized.ColonToken,
                            normalized.GetLastToken(),
                            options
                        )
                    )
                )
            )
            {
                return (normalized, changed);
            }

            (BaseListSyntax result, bool expanded) =
                normalized.Normalize(options, continuationIndentCount, leadingColon, true, newLine, cancellationToken, staysMultiline);

            return (result, changed || expanded);
        }

        /// <summary>
        /// Predicts chopping from entry count, local length, or authored multiline shape, without width measurement.
        /// Hosts use it to place the list before its entries are chopped; overlong compact lists follow host width order.
        /// </summary>
        /// <example>
        /// <code>
        /// // true: more than two entries:
        /// class C : IFirst, ISecond, IThird { }
        /// // false: two entries within 50 characters:
        /// class C : IFirst, ISecond { }
        /// </code></example>
        internal bool RequiresChopping(
            FormattingOptions options,
            CancellationToken cancellationToken,
            bool? staysMultiline = null
        ) =>
            node.Types.Count > 2
            || (
                node.Types.Count > 1
                // Breaks that stay are caught by the other triggers, so the range measures as joined.
                && node.ColonToken.IsJoinedSyntaxWidthExceeded(
                    node.GetLastToken(),
                    50,
                    options.IndentSize,
                    cancellationToken
                )
            )
            // A break the list or an entry's owner will join does not count.
            || (staysMultiline != false && node.Span.IsMultiline(node.SyntaxTree, cancellationToken));

        /// <summary>
        /// Normalizes colon/entry/comma boundaries at the selected entry level.
        /// Joins unguarded entry/comma boundaries while retaining authored multiline shape.
        /// Preserves the colon start, final exterior trivia, protected comma separation, and entry interiors.
        /// </summary>
        /// <example>At entry level one with default options:
        /// <code>
        /// // Before:
        /// class C :
        ///     IFirst, ISecond { }
        /// // After (base-list boundaries only):
        /// class C :
        ///     IFirst,
        ///     ISecond { }
        /// </code></example>
        /// <example>At entry level two after a leading colon:
        /// <code>
        /// // Before (whitespace-only join):
        /// class C
        ///     :
        ///     IFirst, ISecond { }
        /// // After:
        /// class C
        ///     : IFirst, ISecond { }
        /// // Before (a comment guards the join; only the entry start moves):
        /// class C
        ///     : // guard
        ///     IFirst { }
        /// // After:
        /// class C
        ///     : // guard
        ///         IFirst { }
        /// // Before (comma joining preserves the authored multiline list):
        /// interface I
        ///     : System.IDisposable
        ///         , System.ICloneable
        /// { }
        /// // After:
        /// interface I
        ///     : System.IDisposable,
        ///         System.ICloneable
        /// { }
        /// // Before and after (unchanged: the trailing comment protects comma separation):
        /// interface J
        ///     : System.IDisposable // guard
        ///         ,
        ///         System.ICloneable
        /// { }
        /// </code></example>
        private (BaseListSyntax Node, bool Changed) Normalize(
            FormattingOptions options,
            uint continuationIndentCount,
            bool leadingColon,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool? staysMultiline = null
        )
        {
            (node, bool joined) = node.JoinFirstBaseType(leadingColon, cancellationToken);

            bool expanded = expandForWidth || node.RequiresChopping(options, cancellationToken, staysMultiline);

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.ColonToken;
            bool first = true;

            // A single-token entry receives edits from both adjacent boundaries in the same snapshot.
            foreach (SyntaxNodeOrToken part in node.Types.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();

                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    previous.ReformatBoundaryTrivia(
                        part,
                        BoundaryLayout.Structural(continuationIndentCount, expanded && part.IsNode && !first),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (part.IsToken)
                {
                    (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool commaJoined) =
                        previous.JoinWhitespaceOnlyBoundary(part, default, cancellationToken);

                    if (commaJoined)
                    {
                        trailing = joinedTrailing;
                        leading = joinedLeading;
                        trailingChanged = true;
                        leadingChanged = true;
                    }
                }

                if (trailingChanged)
                {
                    SyntaxToken current =
                        replacements.TryGetValue(previous, out SyntaxToken replacement) ? replacement : previous;

                    replacements[previous] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken token = part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();

                    SyntaxToken current =
                        replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;

                    replacements[token] = current.WithLeadingTrivia(leading);
                }

                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
                first = false;
            }

            return replacements.Count == 0
                ? (node, joined)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>Joins a line-leading colon to its first entry using one space; barriers and inline spacing survive.</summary>
        /// <example>
        /// <code>
        /// // Before:
        /// class C
        ///     :
        ///     B { }
        /// // After:
        /// class C
        ///     : B { }
        /// // Before (comment barrier):
        /// class C
        ///     : // guard
        ///         B { }
        /// // After (unchanged, Changed = false):
        /// class C
        ///     : // guard
        ///         B { }
        /// </code></example>
        private (BaseListSyntax Node, bool Changed) JoinFirstBaseType(bool leadingColon, CancellationToken cancellationToken)
        {
            if (!leadingColon || node.Types.Count == 0)
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                node.ColonToken.JoinWhitespaceOnlyBoundary(
                    node.Types[0], SyntaxFactory.TriviaList(SyntaxFactory.Space), cancellationToken
                );

            return changed
                ? (
                    node.WithColonToken(node.ColonToken.WithTrailingTrivia(trailing))
                        .WithTypes(node.Types.Replace(node.Types[0], node.Types[0].WithLeadingTrivia(leading))),
                    true
                )
                : (node, false);
        }
    }

    extension(BaseListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this base list's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// :  A ,  B
        /// // After:
        /// : A, B
        /// ]]></code></example>
        internal (BaseListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this base list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ColonToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Types) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Types) => InlineSeparator.Space,
                _ => null
            };
    }
}

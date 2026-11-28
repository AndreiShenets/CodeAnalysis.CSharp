using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeParameterListSyntaxExtensions
{
    extension(TypeParameterListSyntax node)
    {
        /// <summary>
        /// Normalizes list-owned layout, then applies the final width fallback to a still-inline list.
        /// The host has established placement and completed its earlier width reductions. Measurement reads
        /// the current opener line, including its available prefix, suffix and trivia; entry interiors stay opaque.
        /// A following nonempty parameter list may remove suffix pressure through its independent chopping.
        /// </summary>
        /// <example>At max_line_length = 11 with default indentation after host placement:
        /// <code>
        /// // Before:
        /// class
        ///     C&lt;T, U&gt;;
        /// // After:
        /// class
        ///     C&lt;
        ///         T,
        ///         U
        ///     &gt;;
        /// // Before and after (unchanged: equality fits at max_line_length = 12):
        /// class
        ///     C&lt;T, U&gt;;
        /// </code></example>
        internal (TypeParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (TypeParameterListSyntax normalized, bool changed) =
                node.ReformatLayout(options, indentCount, newLine, cancellationToken);

            if (!normalized.LessThanToken.Span.ConnectsOnTheSameLineWith(
                    normalized.GreaterThanToken.Span,
                    normalized.SyntaxTree,
                    cancellationToken
                )
                || !indentationWalker.GetInContext(node)
                    .IsWidthExceededAfterExpectedParameterChopping(options, indentCount, cancellationToken)
            )
            {
                return (normalized, changed);
            }

            (TypeParameterListSyntax result, bool widthChanged) =
                normalized.Normalize(options, indentCount, true, newLine, cancellationToken);

            return (result, changed || widthChanged);
        }

        /// <summary>
        /// Tests the line holding this list's opener from its first code through <paramref name="last"/>, with
        /// whitespace-only breaks joined, at the structural indentation <paramref name="indentCount"/>. Equality fits.
        /// </summary>
        /// <example>At max_line_length = 20 and level 1, <c>LongDelegate&lt;T&gt;(</c> / <c>)</c> through the
        /// closer: true, for <c>"    LongDelegate&lt;T&gt;()"</c> (21 columns).</example>
        private bool IsJoinedPrefixExceeded(
            SyntaxToken last,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken lineStart = node.LessThanToken;

            while (lineStart.GetPreviousToken() is { RawKind: not 0 } previous
                && previous.Span.ConnectsOnTheSameLineWith(lineStart.Span, node.SyntaxTree, cancellationToken)
            )
            {
                lineStart = previous;
            }

            long indentWidth = (long)indentCount * options.IndentSize;

            return indentWidth >= options.MaxLineLength
                || lineStart.IsJoinedSyntaxWidthExceeded(
                    last,
                    (uint)(options.MaxLineLength - indentWidth),
                    options.IndentSize,
                    cancellationToken
                );
        }

        /// <summary>
        /// Tests generic-list width after accounting for its immediate declaration's expected parameter chopping.
        /// Delegate, type (class, struct, record, extension block), method and local function declarations reuse
        /// the same retained-prefix calculation as their owners.
        /// Other hosts retain full-line measurement; no parent or sibling formatting is executed.
        /// Empty lists, detached openers and protected opener trivia retain full-line width measurement, except that
        /// an empty parameter list spanning lines after a name that leads its line measures the joined prefix
        /// through its closer.
        /// </summary>
        /// <example>At max_line_length = 30:
        /// <code><![CDATA[
        /// // Input:
        /// public partial class C<T>(int first, int second);
        /// // Result: false; the 26-column prefix through '(' fits after expected parameter chopping.
        ///
        /// // Input:
        /// class
        ///     C<TFirstLongParameter, TSecondLongParameter>(int value);
        /// // Result: true; the prefix still exceeds width, so generic expansion remains eligible.
        /// ]]></code></example>
        private bool IsWidthExceededAfterExpectedParameterChopping(
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            ParameterListSyntax? parameters =
                node.Parent switch
                {
                    DelegateDeclarationSyntax declaration => declaration.ParameterList,
                    TypeDeclarationSyntax declaration => declaration.ParameterList,
                    MethodDeclarationSyntax declaration => declaration.ParameterList,
                    LocalFunctionStatementSyntax declaration => declaration.ParameterList,
                    _ => null
                };

            // An empty parameter list that spans lines joins on its own, so once the name leads its line, after the
            // declaration's header moves, the prefix through its ')' measures as joined; code after it on that line
            // belongs to the declaration's own steps.
            bool exceeded =
                parameters is { Parameters.Count: 0 } empty
                && empty.HasMultilineSpan(cancellationToken)
                && !node.LessThanToken.GetPreviousToken()
                    .GetPreviousToken()
                    .Span
                    .ConnectsOnTheSameLineWith(node.LessThanToken.Span, node.SyntaxTree, cancellationToken)
                    ? node.IsJoinedPrefixExceeded(empty.CloseParenToken, options, indentCount, cancellationToken)
                    : node.LessThanToken.IsMaxLineLengthExceeded(options, cancellationToken);

            if (!exceeded)
            {
                return false;
            }

            return parameters is null
                || !parameters.FitsAfterParameterChopping(
                    node.Parent!,
                    node.LessThanToken,
                    options,
                    indentCount,
                    cancellationToken
                );
        }

        /// <summary>
        /// Normalizes entry, comma, and closer boundaries at the supplied opener baseline.
        /// Preserves physical multiline shape, removes owned gaps and joins whitespace-only entry/comma breaks.
        /// Opener placement, exterior trivia, protected comma separation and entry interiors remain unchanged.
        /// Establishes required layout before the final width measurement.
        /// </summary>
        /// <example>
        /// With default options and indentCount = 0 (parent placement already established):
        /// <code><![CDATA[
        /// // Before:
        /// class C<T,
        /// U>
        /// { }
        /// // After:
        /// class C<
        ///     T,
        ///     U
        /// >
        /// { }
        /// ]]></code>
        /// </example>
        private (TypeParameterListSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.Normalize(options, indentCount, false, newLine, cancellationToken);

        /// <summary>
        /// Applies owned boundary normalization to one immutable snapshot, retaining its authored multiline trigger
        /// even when joining a comma removes the only original break. Non-whitespace trivia guards comma joining.
        /// </summary>
        /// <example>At baseline 0 with default options:
        /// <code>
        /// // Before:
        /// class C&lt;T
        /// , U&gt;
        /// { }
        /// // After:
        /// class C&lt;
        ///     T,
        ///     U
        /// &gt;
        /// { }
        /// // Before and after (unchanged: a comment protects the comma boundary):
        /// class C&lt;
        ///     T // retained
        ///     ,
        ///     U
        /// &gt;
        /// { }
        /// </code></example>
        private (TypeParameterListSyntax Node, bool Changed) Normalize(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expanded =
                expandForWidth
                || !node.LessThanToken.Span.ConnectsOnTheSameLineWith(
                    node.GreaterThanToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.LessThanToken;

            // All trivia decisions use the original snapshot;
            // merging token edits preserves both edges of a single-token entry.
            foreach (SyntaxNodeOrToken part in node.Parameters.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                NormalizeBoundary(previous, part, indentCount + 1, expanded && part.IsNode);
                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
            }

            NormalizeBoundary(previous, node.GreaterThanToken, indentCount, expanded);

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Applies the selected layout to this boundary's two trivia edges, merging adjacent token edits.
            // Entry/comma boundaries additionally join across whitespace only; protected trivia prevents joining.
            // At entry level 1 with default options:
            // Before:
            // class C<
            //     T
            //     ,
            //     U
            // >
            // { }
            // After the entry/comma boundary:
            // class C<
            //     T,
            //     U
            // >
            // { }
            // Before and after (unchanged: the comment protects separation):
            // class C<
            //     T // retained
            //     ,
            //     U
            // >
            // { }
            void NormalizeBoundary(
                SyntaxToken preceding,
                SyntaxNodeOrToken following,
                uint indentation,
                bool required
            )
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Attached(indentation, required).WithCommentIndent(indentCount + 1),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (following.IsKind(SyntaxKind.CommaToken))
                {
                    (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool joined) =
                        preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                    if (joined)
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
                        replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;

                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken first = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();

                    SyntaxToken current =
                        replacements.TryGetValue(first, out SyntaxToken replacement) ? replacement : first;

                    replacements[first] = current.WithLeadingTrivia(leading);
                }
            }
        }
    }

    extension(TypeParameterListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this type parameter list's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// < T ,  U >
        /// // After:
        /// <T, U>
        /// ]]></code></example>
        internal (TypeParameterListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this type parameter list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.LessThanToken) => InlineSeparator.None,
                _ when left.IsIn(node.Parameters) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
                _ => null
            };
    }
}

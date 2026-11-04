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
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (TypeParameterListSyntax normalized, bool changed) =
                node.ReformatLayout(options, indentCount, newLine, cancellationToken);

            if (!normalized.LessThanToken.Span.ConnectsOnTheSameLineWith(
                    normalized.GreaterThanToken.Span,
                    normalized.SyntaxTree,
                    cancellationToken
                )
                || !node.IsWidthExceededAfterExpectedParameterChopping(options, indentCount, cancellationToken)
            )
            {
                return (normalized, changed);
            }

            (TypeParameterListSyntax result, bool widthChanged) =
                normalized.Normalize(options, indentCount, true, newLine, cancellationToken);

            return (result, changed || widthChanged);
        }

        /// <summary>
        /// Tests generic-list width after accounting for its immediate declaration's expected parameter chopping.
        /// Delegate, class and method declarations reuse the same retained-prefix calculation as their owners.
        /// Other hosts retain full-line measurement; no parent or sibling formatting is executed.
        /// Empty lists, detached openers and protected opener trivia retain full-line width measurement.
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
            if (!node.LessThanToken.IsMaxLineLengthExceeded(options, cancellationToken))
            {
                return false;
            }

            ParameterListSyntax? parameters =
                node.Parent switch
                {
                    DelegateDeclarationSyntax declaration => declaration.ParameterList,
                    ClassDeclarationSyntax declaration => declaration.ParameterList,
                    MethodDeclarationSyntax declaration => declaration.ParameterList,
                    _ => null
                };

            SyntaxToken first = node.LessThanToken;

            while (first.GetPreviousToken() is { RawKind: not 0 } previous
                && previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
            )
            {
                cancellationToken.ThrowIfCancellationRequested();
                first = previous;
            }

            return parameters is null
                || !parameters.FitsAfterParameterChopping(first, options, indentCount, cancellationToken);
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

            /// <summary>
            /// Applies the selected layout to this boundary's two trivia edges, merging adjacent token edits.
            /// Entry/comma boundaries additionally join across whitespace only; protected trivia prevents joining.
            /// </summary>
            /// <example>At entry level 1 with default options:
            /// <code>
            /// // Before:
            /// class C&lt;
            ///     T
            ///     ,
            ///     U
            /// &gt;
            /// { }
            /// // After the entry/comma boundary:
            /// class C&lt;
            ///     T,
            ///     U
            /// &gt;
            /// { }
            /// // Before and after (unchanged: the comment protects separation):
            /// class C&lt;
            ///     T // retained
            ///     ,
            ///     U
            /// &gt;
            /// { }
            /// </code></example>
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
}

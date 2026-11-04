using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParameterListSyntaxExtensions
{
    extension(ParameterListSyntax node)
    {
        /// <summary>
        /// Predicts whether this inline nonempty list's independent chopping leaves a fitting header.
        /// Measures from the supplied first token on that line through '(' with structural indentation.
        /// Empty, multiline or detached lists and protected opener trivia cannot supply this reduction.
        /// No parameter layout is generated, applied or requested.
        /// </summary>
        /// <example>At baseline 0 with max_line_length = 30:
        /// <code><![CDATA[
        /// // Input: delegate void D<T>(T first, T second);
        /// // Result: true; "delegate void D<T>(" fits.
        /// // Input: delegate System.Action LongDelegate<T>(T value);
        /// // Result: false; the retained prefix still exceeds 30.
        /// ]]></code></example>
        internal bool FitsAfterParameterChopping(
            SyntaxToken first,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (node.Parameters.Count == 0
                || !node.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
                || !first.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                || node.OpenParenToken.TrailingTrivia.Any(static trivia =>
                    !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                )
            )
            {
                return false;
            }

            ulong indentationWidth = (ulong)indentCount * options.IndentSize;

            return indentationWidth < options.MaxLineLength
                && !first.IsLineLengthExceeded(
                    node.OpenParenToken,
                    options.MaxLineLength - (uint)indentationWidth,
                    options.IndentSize,
                    cancellationToken
                );
        }

        /// <summary>
        /// Joins owned whitespace-only boundaries and normalizes parameters and the closer at the supplied baseline.
        /// Chops a nonempty list when authored multiline or when its current source line exceeds the width limit.
        /// </summary>
        /// <remarks>
        /// Preserves opener placement, parameter interiors, exterior trivia, and already-inline spacing.
        /// Comments and directives protect comma separation and empty-list interiors from joining.
        /// </remarks>
        /// <example>
        /// Four-space indentation, <c>indentCount = 1</c>, and <c>max_line_length = 35</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(int first, int second) { }
        /// }
        /// // After replacing the list (Changed = true; body placement belongs to the method):
        /// class C
        /// {
        ///     void M(
        ///         int first,
        ///         int second
        ///     ) { }
        /// }
        /// </code>
        /// </example>
        internal (ParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ParameterListSyntax result, bool normalized) =
                node.Reformat(options, indentCount, false, newLine, cancellationToken);

            bool widthChanged = false;

            if (result.Parameters.Count > 0
                && !result.IsMultiline(cancellationToken)
                && result.OpenParenToken.IsMaxLineLengthExceeded(options, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.Reformat(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Applies owned joins and required multiline normalization, with optional explicit chopping.
        /// A caller scheduling width separately can normalize without measuring or expanding a compact list.
        /// </summary>
        /// <example>With default options, baseline 0 and expandForWidth = false:
        /// <code>
        /// // Before:
        /// delegate void D(int first,
        /// int second);
        /// // After:
        /// delegate void D(
        ///     int first,
        ///     int second
        /// );
        /// // Before and after (unchanged: compact layout is retained without a width request):
        /// delegate void E(int first, int second);
        /// </code></example>
        internal (ParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expanded = node.IsMultiline(cancellationToken) || expandForWidth;

            (ParameterListSyntax result, bool joined) = node.JoinOwnedBoundaries(cancellationToken);

            if (result.Parameters.Count == 0)
            {
                expanded = result.IsMultiline(cancellationToken);
            }

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Parameters.GetWithSeparators(),
                    result.CloseParenToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Selects parameter/comma boundaries and empty interiors for whitespace-only joining.
        /// Only boundary trivia changes; comment/directive guards, parameter interiors and exterior placement survive.
        /// </summary>
        /// <example>With any indentation options:
        /// <code>
        /// // Before:
        /// delegate void D(
        ///     int first
        ///     , int second
        /// );
        /// // After this operation only:
        /// delegate void D(
        ///     int first, int second
        /// );
        /// // Before:
        /// delegate void E(
        /// );
        /// // After:
        /// delegate void E();
        /// // Before and after (unchanged: the comment protects separation):
        /// delegate void F(
        /// /* reserved */
        /// );
        /// </code></example>
        private (ParameterListSyntax Node, bool Changed) JoinOwnedBoundaries(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            if (node.Parameters.Count == 0)
            {
                Join(node.OpenParenToken, node.CloseParenToken);
            }
            else
            {
                for (int index = 0; index < node.Parameters.SeparatorCount; index++)
                {
                    Join(node.Parameters[index].GetLastToken(), node.Parameters.GetSeparator(index));
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            void Join(SyntaxToken previous, SyntaxToken following)
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[following] = following.WithLeadingTrivia(leading);
                }
            }
        }

        private bool IsMultiline(CancellationToken cancellationToken) =>
            !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.CloseParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }
}

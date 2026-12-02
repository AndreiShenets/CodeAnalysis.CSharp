using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AnonymousObjectCreationExpressionSyntaxExtensions
{
    private const int CompactMemberLimit = 3;
    private const uint CompactTextLimit = 50;

    extension(AnonymousObjectCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats an anonymous creation's braces, member starts and commas at creation baseline B. A multiline
        /// or expanded body puts <c>{</c> and <c>}</c> on their own lines at B and members at B + 1, joining
        /// whitespace-only comma breaks and removing gaps. A compact body stays inline unless
        /// <see cref="WillExpand"/> selects it; an empty multiline body keeps its shape. Member interiors stay with
        /// their owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         new {
        ///             First = 1
        ///             , Second = 2
        ///         }
        /// // After:
        ///         new
        ///         {
        ///             First = 1,
        ///             Second = 2
        ///         }
        /// // Before and after (unchanged):
        ///         new { First = 1, Second = 2 }
        /// </code></example>
        internal (AnonymousObjectCreationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool expanded =
                node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
                || node.WillExpand(options, indentationWalker, cancellationToken);

            (AnonymousObjectCreationExpressionSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            bool placed = false;

            if (expanded)
            {
                (result, placed) =
                    result.ReformatBoundaries(
                        [result.NewKeyword, result.OpenBraceToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBraceToken,
                    result.Initializers.GetWithSeparators(),
                    result.CloseBraceToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || placed || normalized);
        }

        /// <summary>
        /// Predicts whether this creation will be multiline after its own formatting at its current position:
        /// it already spans lines, or <see cref="WillExpand"/> expands it. Read-only.
        /// </summary>
        /// <example><c>new { A = 1, B = 2, C = 3, D = 4 }</c> returns true; <c>new { A = 1 }</c> returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
            || node.WillExpand(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Whether this list is authored multiline: a break remains at an owned boundary or inside an entry that
        /// will be multiline. A break inside an entry that the entry's owner will join does not count.
        /// </summary>
        /// <example>See <see cref="MultilinePredictionExtensions"/> for the shared rule.</example>
        private bool IsAuthoredMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.OpenBraceToken,
                node.Initializers.GetWithSeparators(),
                node.CloseBraceToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Decides expansion of a nonempty compact body: more than three members, <c>new {…}</c> longer than 50
        /// characters, <c>{</c> on its own line, a member that will become multiline, or a line past max width.
        /// </summary>
        /// <example>
        /// <code>
        /// new { A = 1, B = 2, C = 3, D = 4 }                   // true: four members
        /// new { Alpha = 1, Bravo = 2, CharlieDelta = 30000 }   // false: three members, exactly 50 characters
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Initializers.Count > 0
            && (
                node.Initializers.Count > CompactMemberLimit
                // Breaks that stay are caught by the other triggers, so the range measures as joined.
                || node.NewKeyword.IsJoinedSyntaxWidthExceeded(
                    node.CloseBraceToken,
                    CompactTextLimit,
                    options.IndentSize,
                    cancellationToken
                )
                || !node.NewKeyword.Span.ConnectsOnTheSameLineWith(
                    node.OpenBraceToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                || node.Initializers.Any(
                    member => member.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
                // Without those triggers, any break that remains is one a member's owner will join, so the line
                // measures as joined.
                || (
                    node.HasMultilineSpan(cancellationToken)
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            node,
                            node.NewKeyword,
                            node.CloseBraceToken,
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(node, node, options)
                )
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// new
        /// {
        ///     First = 1
        ///     , Second = 2
        /// }
        /// // After this operation only:
        /// new
        /// {
        ///     First = 1, Second = 2
        /// }
        /// </code></example>
        private (AnonymousObjectCreationExpressionSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Initializers.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Initializers[index].GetLastToken();
                SyntaxToken comma = node.Initializers.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(AnonymousObjectCreationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this anonymous object creation expression's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// new  {  A = 1 ,  B = 2  }
        /// // After:
        /// new { A = 1, B = 2 }
        /// ]]></code></example>
        internal (AnonymousObjectCreationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this anonymous object creation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NewKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsSeparatorOf(node.Initializers) => InlineSeparator.Space,
                _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                _ when right.IsSeparatorOf(node.Initializers) => InlineSeparator.None,
                _ => null
            };
    }
}

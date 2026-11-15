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
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);

            bool expanded =
                node.IsBodyMultiline(cancellationToken)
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
            node.HasMultilineSpan(cancellationToken)
            || node.WillExpand(options, indentationWalker, cancellationToken);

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
            && !node.IsBodyMultiline(cancellationToken)
            && (
                node.Initializers.Count > CompactMemberLimit
                || node.NewKeyword.IsLineLengthExceeded(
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
                || indentationWalker.IsMaxLineLengthExceeded(node, node, options)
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

        private bool IsBodyMultiline(CancellationToken cancellationToken) =>
            !node.OpenBraceToken.Span.ConnectsOnTheSameLineWith(
                node.CloseBraceToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }
}

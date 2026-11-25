using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class GenericNameSyntaxExtensions
{
    extension(GenericNameSyntax node)
    {
        /// <summary>
        /// Formats the generic name's only owned boundary, between the identifier and the type-argument opener.
        /// A whitespace-only break joins with no separator; already-inline spacing is preserved. Protective trivia
        /// keeps the opener on its own line one level beyond the name, with gaps removed. Whole-name placement,
        /// the identifier and the type-argument list interior stay with their owners; there is no width step.
        /// </summary>
        /// <example>At field level 1:
        /// <code><![CDATA[
        /// // Before:
        ///     System.Tuple
        ///         <int> first;
        ///     System.Tuple // type
        /// <int> second;
        /// // After:
        ///     System.Tuple<int> first;
        ///     System.Tuple // type
        ///         <int> second;
        /// ]]></code></example>
        internal (GenericNameSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken identifier = node.Identifier;
            SyntaxToken opener = node.TypeArgumentList.LessThanToken;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                identifier.JoinWhitespaceOnlyBoundary(opener, default, cancellationToken);

            if (joined)
            {
                return (
                    node.ReplaceTokens(
                        [identifier, opener],
                        (original, _) =>
                            original == identifier
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                );
            }

            if (identifier.Span.ConnectsOnTheSameLineWith(opener.Span, node.SyntaxTree, cancellationToken))
            {
                return (node, false);
            }

            // A guarded opener still sharing a comment's final line is separated to its own-line level.
            TypeArgumentListSyntax contextualList = indentationWalker.GetInContext(node).TypeArgumentList;

            uint openerIndentCount =
                indentationWalker.GetIndentCount(contextualList)
                + (indentationWalker.IsLeading(contextualList.LessThanToken) ? 0u : 1u);

            return node.ReformatBoundaries(
                [identifier, node.TypeArgumentList],
                BoundaryLayout.Structural(openerIndentCount, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this name will be multiline after formatting: a protected identifier/opener break
        /// remains, or the type-argument list will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// List<
        /// >              // false: the omitted list collapses
        /// Tuple // type
        ///     <int>      // true: the guarded break remains
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken identifier = node.Identifier;
            SyntaxToken opener = node.TypeArgumentList.LessThanToken;

            bool separated =
                !identifier.Span.ConnectsOnTheSameLineWith(opener.Span, node.SyntaxTree, cancellationToken)
                && !identifier.JoinWhitespaceOnlyBoundary(opener, default, cancellationToken).Changed;

            return separated
                || node.TypeArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken);
        }
    }

    extension(GenericNameSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this generic name's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// I <T>
        /// // After:
        /// I<T>
        /// ]]></code></example>
        internal (GenericNameSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this generic name's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ => null
            };
    }
}

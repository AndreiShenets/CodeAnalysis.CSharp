using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ScopedTypeSyntaxExtensions
{
    extension(ScopedTypeSyntax node)
    {
        /// <summary>
        /// Normalizes the <c>scoped</c>/type boundary at the continuation level, starting a line before a type
        /// that will be multiline after its own formatting, then moves the type below <c>scoped</c> while its line
        /// is still over width. Preserves authored code-line separation, inline spacing, exterior trivia and the
        /// type's interior; the host owns placement before <c>scoped</c>, and a ref type keeps its own parts.
        /// </summary>
        /// <example>With statement level 2 and continuationIndentCount = 3:
        /// <code>
        /// // Before:
        ///         scoped
        ///
        ///         ref readonly int alias = ref f;
        /// // After (Changed = true):
        ///         scoped
        ///             ref readonly int alias = ref f;
        /// </code>
        /// With max_line_length = 30, after the declaration moved its declarator:
        /// <code>
        /// // Before:
        ///         scoped ref readonly int
        ///             alias = ref f;
        /// // After (Changed = true):
        ///         scoped
        ///             ref readonly int
        ///             alias = ref f;
        /// </code>
        /// </example>
        internal (ScopedTypeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint continuationIndentCount = indentationWalker.GetIndentCount(node) + 1;

            (ScopedTypeSyntax result, bool changed) =
                node.ReformatBoundaries(
                    [node.ScopedKeyword, node.Type],
                    BoundaryLayout.Structural(
                        continuationIndentCount,
                        breakRequired: node.Type.WillBeMultiline(options, indentationWalker, cancellationToken)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            SyntaxToken typeStart = result.Type.GetFirstToken();

            bool typeInline =
                result.ScopedKeyword.Span.ConnectsOnTheSameLineWith(typeStart.Span, result.SyntaxTree, cancellationToken);

            if (typeInline
                && indentationWalker.IsMaxLineLengthExceeded(node, result, typeStart, options)
                && !(indentationWalker.StartsHost(node) && typeStart.FollowsNarrowLeftPart(options, cancellationToken))
                && !FitsAfterFollowingReduction(result)
            )
            {
                (result, _) =
                    result.ReformatBoundaries(
                        [result.ScopedKeyword, result.Type],
                        BoundaryLayout.Structural(continuationIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed = true;
            }

            return (result, changed);

            // The value split after '=' applies first, from the right; the type moves only when that does not fit.
            bool FitsAfterFollowingReduction(ScopedTypeSyntax candidate)
            {
                ScopedTypeSyntax contextual = (ScopedTypeSyntax)indentationWalker.GetInContext(node, candidate);

                return contextual.FitsAfterFollowingReduction(contextual.Type.GetFirstToken(), options, cancellationToken);
            }
        }
    }

    extension(ScopedTypeSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this scoped type's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// scoped  ref readonly int
        /// // After:
        /// scoped ref readonly int
        /// ]]></code></example>
        internal (ScopedTypeSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this scoped type's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ScopedKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

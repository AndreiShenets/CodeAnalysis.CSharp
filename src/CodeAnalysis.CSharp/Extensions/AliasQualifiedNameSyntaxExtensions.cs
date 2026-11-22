using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AliasQualifiedNameSyntaxExtensions
{
    extension(AliasQualifiedNameSyntax node)
    {
        /// <summary>
        /// Formats the alias-qualified name's owned boundaries, alias/<c>::</c> and <c>::</c>/name. A
        /// whitespace-only break joins with no separator; already-inline spacing is preserved. Protective trivia
        /// keeps the following part on its own line one level beyond the code leading the name's first line,
        /// with gaps removed. The name's interior and whole-name placement stay with their owners; there is no
        /// width step.
        /// </summary>
        /// <example>At field level 1:
        /// <code><![CDATA[
        /// // Before:
        ///     global
        ///         ::System.Int32 first;
        ///     global // alias
        /// ::System.Int32 second;
        /// // After:
        ///     global::System.Int32 first;
        ///     global // alias
        ///         ::System.Int32 second;
        /// ]]></code></example>
        internal (AliasQualifiedNameSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            // A guarded separator still sharing a comment's final line is separated to its own-line level.
            uint indentCount =
                indentationWalker.GetIndentCount(node.ColonColonToken)
                + (indentationWalker.IsLeading(node.ColonColonToken) ? 0u : 1u);

            (AliasQualifiedNameSyntax joined, bool joinChanged) =
                node.JoinSeparatorBoundaries(
                    node.Alias.Identifier,
                    node.ColonColonToken,
                    node.Name.Identifier,
                    cancellationToken
                );

            (AliasQualifiedNameSyntax placed, bool placeChanged) =
                joined.ReformatBoundaries(
                    [joined.Alias, joined.ColonColonToken, joined.Name],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (placed, joinChanged || placeChanged);
        }

        /// <summary>
        /// Predicts whether this name will be multiline after formatting: a protected boundary break remains,
        /// or the name part will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// global
        ///     ::System     // false: the whitespace-only break joins
        /// global // alias
        ///     ::System     // true: the guarded break remains
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Alias.Identifier.KeepsSeparatedFrom(node.ColonColonToken, cancellationToken)
            || node.ColonColonToken.KeepsSeparatedFrom(node.Name.Identifier, cancellationToken)
            || node.Name.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(AliasQualifiedNameSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this alias qualified name's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// global :: System
        /// // After:
        /// global::System
        /// ]]></code></example>
        internal (AliasQualifiedNameSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this alias qualified name's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Alias) => InlineSeparator.None,
                _ when left.Is(node.ColonColonToken) => InlineSeparator.None,
                _ => null
            };
    }
}

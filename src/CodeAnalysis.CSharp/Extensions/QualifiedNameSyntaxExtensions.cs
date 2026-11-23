using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class QualifiedNameSyntaxExtensions
{
    extension(QualifiedNameSyntax node)
    {
        /// <summary>
        /// Formats the qualified name's owned boundaries, left/dot and dot/right. A whitespace-only break joins
        /// with no separator; already-inline spacing is preserved. Protective trivia keeps the following part on
        /// its own line one level beyond the code leading the name's first line, with gaps removed. Nested names
        /// share that line, so all their separated parts share one level. Left and right interiors and whole-name
        /// placement stay with their owners; there is no width step.
        /// </summary>
        /// <example>At field level 1:
        /// <code><![CDATA[
        /// // Before:
        ///     System
        ///         .Int32 first;
        ///     System // namespace
        /// .Int32 second;
        /// // After:
        ///     System.Int32 first;
        ///     System // namespace
        ///         .Int32 second;
        /// ]]></code></example>
        internal (QualifiedNameSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            // The dot resolves in context: a reconciled name is detached from the line its baseline depends on.
            SyntaxToken dot = indentationWalker.GetInContext(node).DotToken;

            // A guarded dot still sharing a comment's final line is separated to its own-line level.
            uint indentCount =
                indentationWalker.GetIndentCount(dot)
                + (indentationWalker.IsLeading(dot) ? 0u : 1u);

            (QualifiedNameSyntax joined, bool joinChanged) =
                node.JoinSeparatorBoundaries(
                    node.Left.GetLastToken(),
                    node.DotToken,
                    node.Right.Identifier,
                    cancellationToken
                );

            (QualifiedNameSyntax placed, bool placeChanged) =
                joined.ReformatBoundaries(
                    [joined.Left, joined.DotToken, joined.Right],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (placed, joinChanged || placeChanged);
        }

        /// <summary>
        /// Predicts whether this name will be multiline after formatting: a protected boundary break remains,
        /// or the left or right part will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// System
        ///     .Int32       // false: the whitespace-only break joins
        /// System // root
        ///     .Int32       // true: the guarded break remains
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Left.GetLastToken().KeepsSeparatedFrom(node.DotToken, cancellationToken)
            || node.DotToken.KeepsSeparatedFrom(node.Right.Identifier, cancellationToken)
            || node.Left.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.Right.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(QualifiedNameSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this qualified name's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// N . I
        /// // After:
        /// N.I
        /// ]]></code></example>
        internal (QualifiedNameSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this qualified name's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Left) => InlineSeparator.None,
                _ when left.Is(node.DotToken) => InlineSeparator.None,
                _ => null
            };
    }
}

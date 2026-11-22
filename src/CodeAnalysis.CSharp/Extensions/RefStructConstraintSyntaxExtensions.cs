using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RefStructConstraintSyntaxExtensions
{
    extension(RefStructConstraintSyntax node)
    {
        /// <summary>
        /// Formats the owned <c>ref</c> / <c>struct</c> boundary without joining: an authored break stays with gaps
        /// removed, and a separated <c>struct</c> aligns with <c>ref</c> one level beyond the code leading the
        /// <c>allows</c> line. While the line holding both keywords is still overlong, <c>struct</c> moves there.
        /// The allows clause owns the constraint's start.
        /// </summary>
        /// <example>With default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : allows
        ///             ref
        ///
        ///             struct
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : allows
        ///             ref
        ///             struct
        /// { }
        /// // Before (max_line_length = 21):
        /// class C<T>
        ///     where T
        ///         : allows
        ///             ref struct
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : allows
        ///             ref
        ///             struct
        /// { }
        /// // Before and after (unchanged at default width):
        /// class C<T> where T : allows ref  struct { }
        /// ]]></code></example>
        internal (RefStructConstraintSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint structIndentCount = indentationWalker.GetIndentCount(node.StructKeyword);

            (RefStructConstraintSyntax result, bool changed) =
                node.ReformatBoundaries(
                    [node.RefKeyword, node.StructKeyword],
                    BoundaryLayout.Structural(structIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            if (!result.RefKeyword.Span.ConnectsOnTheSameLineWith(
                    result.StructKeyword.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                || !indentationWalker.IsMaxLineLengthExceeded(node, result, result.StructKeyword, options)
            )
            {
                return (result, changed);
            }

            (result, _) =
                result.ReformatBoundaries(
                    [result.RefKeyword, result.StructKeyword],
                    BoundaryLayout.Structural(structIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, true);
        }

        /// <summary>
        /// Predicts whether this constraint will be multiline after formatting: an authored <c>ref</c> /
        /// <c>struct</c> break always remains. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// ref struct        // false
        /// ref
        /// struct            // true
        /// </code></example>
        internal bool WillBeMultiline(CancellationToken cancellationToken) =>
            !node.RefKeyword.Span.ConnectsOnTheSameLineWith(
                node.StructKeyword.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    extension(RefStructConstraintSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this ref struct constraint's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ref  struct
        /// // After:
        /// ref struct
        /// ]]></code></example>
        internal (RefStructConstraintSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this ref struct constraint's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.RefKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

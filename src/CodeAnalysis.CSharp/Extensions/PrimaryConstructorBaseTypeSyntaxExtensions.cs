using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PrimaryConstructorBaseTypeSyntaxExtensions
{
    extension(PrimaryConstructorBaseTypeSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-separated type/argument opener without a space; otherwise normalizes
        /// that boundary at one continuation level beyond the parent-supplied entry start.
        /// </summary>
        /// <remarks>
        /// Preserves entry placement, inline spacing, child interiors, and exterior trivia.
        /// Protective trivia prevents joining; shared normalization preserves comment ownership and directives.
        /// Argument starts and the closer remain argument-list-owned, including after opener movement.
        /// </remarks>
        /// <example>
        /// With four-space indentation at entry level 1, replacing only the primary-base entry:
        /// <code>
        /// // Before:
        /// class C(int value)
        ///     : B
        ///         (value)
        /// { }
        /// // After (Changed = true):
        /// class C(int value)
        ///     : B(value)
        /// { }
        /// // Before:
        /// class C(int value)
        ///     : B // arguments
        /// (value)
        /// { }
        /// // After (Changed = true; the comment prevents joining):
        /// class C(int value)
        ///     : B // arguments
        ///         (value)
        /// { }
        /// // Before and After (Changed = false; the protected opener is already placed):
        /// class C(int value)
        ///     : B // arguments
        ///         (value)
        /// { }
        /// </code>
        /// </example>
        internal (PrimaryConstructorBaseTypeSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint entryIndentCount = indentationWalker.GetIndentCount(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.Type.GetLastToken().JoinWhitespaceOnlyBoundary(
                    node.ArgumentList,
                    default,
                    cancellationToken
                );

            if (joined)
            {
                return (
                    node.WithType(node.Type.WithTrailingTrivia(trailing))
                        .WithArgumentList(node.ArgumentList.WithLeadingTrivia(leading)),
                    true
                );
            }

            return node.ReformatBoundaries(
                [node.Type, node.ArgumentList],
                BoundaryLayout.Structural(entryIndentCount + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(PrimaryConstructorBaseTypeSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this primary constructor base type's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// B ()
        /// // After:
        /// B()
        /// ]]></code></example>
        internal (PrimaryConstructorBaseTypeSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this primary constructor base type's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Type) => InlineSeparator.None,
                _ => null
            };
    }
}

using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class VariableDeclaratorSyntaxExtensions
{
    extension(VariableDeclaratorSyntax node)
    {
        /// <summary>
        /// Formats the boundary from the identifier to its initializer or fixed-buffer argument list.
        /// An initializer equals alone on its line joins the identifier with one space at a whitespace-only boundary.
        /// Separated initializers retain their authored break at one level beyond the supplied declarator
        /// baseline, with structural gaps removed. Whitespace-only breaks before a fixed-buffer bracket
        /// join without a separator; protective trivia keeps the bracket at the continuation level.
        /// Inline spacing and child interiors remain unchanged. The containing declaration owns the
        /// identifier's start; EqualsValueClause owns value placement and width splitting after equals.
        /// </summary>
        /// <example>At declarator baseline 1 with four-space indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int Value
        ///
        /// = 1;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int Value
        ///         = 1;
        /// }
        /// </code></example>
        /// <example>At declarator baseline 1 with four-space indentation:
        /// <code>
        /// // Before:
        /// unsafe struct S
        /// {
        ///     fixed int Buffer
        ///         [4];
        /// }
        /// // After:
        /// unsafe struct S
        /// {
        ///     fixed int Buffer[4];
        /// }
        /// // Before and after (unchanged: the comment protects the bracket's separation):
        /// unsafe struct S
        /// {
        ///     fixed int Guarded // size
        ///         [4];
        /// }
        /// </code></example>
        internal (VariableDeclaratorSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool joined = false;

            if (node.ArgumentList is { } argumentList)
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    node.Identifier.JoinWhitespaceOnlyBoundary(argumentList, default, cancellationToken);

                if (changed)
                {
                    node =
                        node.WithIdentifier(node.Identifier.WithTrailingTrivia(trailing))
                            .WithArgumentList(argumentList.WithLeadingTrivia(leading));

                    joined = true;
                }
            }

            if (node.Initializer is { } initializer)
            {
                (node, bool equalsJoined) = node.JoinLoneEquals(initializer, cancellationToken);

                joined |= equalsJoined;
            }

            SyntaxNode? child = node.ArgumentList ?? (SyntaxNode?)node.Initializer;

            if (child is null)
            {
                return (node, joined);
            }

            (VariableDeclaratorSyntax result, bool boundaryChanged) =
                node.ReformatBoundaries(
                    [node.Identifier, child],
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || boundaryChanged);
        }
    }

    extension(VariableDeclaratorSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this variable declarator's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// i  = 0
        /// // After:
        /// i = 0
        /// ]]></code></example>
        internal (VariableDeclaratorSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this variable declarator's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when right.Is(node.Initializer) => InlineSeparator.Space,
                _ when right.Is(node.ArgumentList) => InlineSeparator.None,
                _ => null
            };
    }
}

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
        /// Requests argument-list-owned width chopping when a joined compact entry exceeds its current line limit.
        /// </summary>
        /// <remarks>
        /// Owned boundary edits preserve entry placement, inline spacing, child interiors, and exterior trivia.
        /// Width requests delegate argument boundaries to their existing owner, using the attached entry baseline.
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
        /// <example>With max_line_length = 40 and four-space indentation, the original lines fit,
        /// but joining creates a 44-character line. The argument-list owner chops at the attached baseline:
        /// <code>
        /// // Before:
        /// class C(int value)
        ///     : LongBase
        ///         (value + value, value + value)
        /// { }
        /// // After:
        /// class C(int value)
        ///     : LongBase(
        ///         value + value,
        ///         value + value
        ///     )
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
                PrimaryConstructorBaseTypeSyntax result =
                    node.WithType(node.Type.WithTrailingTrivia(trailing))
                        .WithArgumentList(node.ArgumentList.WithLeadingTrivia(leading));

                // A compact joined entry shares its first line with the opener. Measure in the available
                // parent context before the ordinary child visit loses that exterior prefix on detachment.
                if (!result.Span.IsMultiline(result.SyntaxTree, cancellationToken)
                    && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
                )
                {
                    (ArgumentListSyntax arguments, bool changed) =
                        result.ArgumentList.Reformat(
                            options,
                            entryIndentCount,
                            expandForWidth: true,
                            newLine,
                            cancellationToken
                        );

                    if (changed)
                    {
                        result = result.WithArgumentList(arguments);
                    }
                }

                return (result, true);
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
}

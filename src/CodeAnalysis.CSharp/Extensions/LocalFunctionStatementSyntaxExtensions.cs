using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LocalFunctionStatementSyntaxExtensions
{
    extension(LocalFunctionStatementSyntax node)
    {
        /// <summary>
        /// Separates a multiline local function's header from its last attribute list at the statement baseline.
        /// Observes the header-through-terminator span; changes only the attribute/header trivia.
        /// Attribute interiors, grouping, other header boundaries, and body placement remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and indentCount = 2; the containing block has placed the statement:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         [System.Obsolete] void Local()
        ///         { }
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         [System.Obsolete]
        ///         void Local()
        ///         { }
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatAttributePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.AttributeLists.Count == 0)
            {
                return (node, false);
            }

            SyntaxToken firstHeader = node.Modifiers.Count > 0 ? node.Modifiers[0] : node.ReturnType.GetFirstToken();
            if (firstHeader.Span.ConnectsOnTheSameLineWith(node.GetLastToken().Span, node.SyntaxTree, cancellationToken))
            {
                return (node, false);
            }

            SyntaxToken attributeEnd = node.AttributeLists.Last().GetLastToken();
            if (!attributeEnd.Span.ConnectsOnTheSameLineWith(firstHeader.Span, node.SyntaxTree, cancellationToken))
            {
                // Existing separation retains its authored gaps; only correct the header's leading indentation.
                (SyntaxTriviaList trivia, bool changed) =
                    firstHeader.ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

                return changed ? (node.ReplaceToken(firstHeader, firstHeader.WithLeadingTrivia(trivia)), true) : (node, false);
            }

            (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                attributeEnd.ReformatBoundaryTrivia(
                    firstHeader,
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            if (!trailingChanged && !leadingChanged)
            {
                return (node, false);
            }

            // Replace both distinct edge tokens against the same snapshot; no descendant indentation shifts.
            return (
                node.ReplaceTokens(
                    [attributeEnd, firstHeader],
                    (original, _) => original == attributeEnd
                        ? original.WithTrailingTrivia(trailing)
                        : original.WithLeadingTrivia(leading)
                ),
                true
            );
        }
    }
}

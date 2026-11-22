using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ElseClauseSyntaxExtensions
{
    extension(ElseClauseSyntax node)
    {
        /// <summary>
        /// Places the else clause's statement. A nested if stays on the <c>else</c> line, joining a
        /// whitespace-only break with one space; protective trivia keeps it on its own line at baseline + 1.
        /// Any other statement always starts its own line: a block at the clause baseline, others at baseline + 1.
        /// Removes blank lines at this boundary; standalone comments use the statement's baseline.
        /// </summary>
        /// <remarks>
        /// The if statement places the <c>else</c> keyword. Nested if, block and statement interiors remain
        /// unchanged for their own owners.
        /// </remarks>
        /// <example>With clause level 2 and default options:
        /// <code>
        /// // Before:
        ///         else
        ///             if (b)
        /// // After (Changed = true; the nested if places its own parts):
        ///         else if (b)
        /// // Before:
        ///         else return;
        /// // After (Changed = true):
        ///         else
        ///             return;
        /// </code>
        /// <c>else // note</c> followed by a nested if keeps the comment and places <c>if</c> at level 3.
        /// </example>
        internal (ElseClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            if (node.Statement is IfStatementSyntax)
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                    node.ElseKeyword.JoinWhitespaceOnlyBoundary(
                        node.Statement,
                        SyntaxFactory.TriviaList(SyntaxFactory.Space),
                        cancellationToken
                    );

                ElseClauseSyntax joinedNode =
                    joined
                        ? node.WithElseKeyword(node.ElseKeyword.WithTrailingTrivia(trailing))
                            .WithStatement(node.Statement.WithLeadingTrivia(leading))
                        : node;

                (ElseClauseSyntax result, bool placed) =
                    joinedNode.ReformatBoundaries(
                        [joinedNode.ElseKeyword, joinedNode.Statement],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                return (result, joined || placed);
            }

            uint statementIndentCount =
                node.Statement is BlockSyntax
                    ? indentCount
                    : indentCount + 1;

            return node.ReformatBoundaries(
                [node.ElseKeyword, node.Statement],
                BoundaryLayout.Structural(statementIndentCount, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(ElseClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this else clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// else  { }
        /// // After:
        /// else { }
        /// ]]></code></example>
        internal (ElseClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this else clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ElseKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

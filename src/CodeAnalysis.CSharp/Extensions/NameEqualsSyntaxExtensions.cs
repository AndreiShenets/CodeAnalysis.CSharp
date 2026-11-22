using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class NameEqualsSyntaxExtensions
{
    extension(NameEqualsSyntax node)
    {
        /// <summary>
        /// Formats only the name/equals boundary after the host establishes the name's start.
        /// An equals alone on its line joins the name with one space at a whitespace-only boundary, even when
        /// the joined line exceeds the maximum width. Otherwise a separated equals removes structural gaps and
        /// starts one level beyond the name's structural start, keeping protective comments.
        /// Inline spacing, the name's interior and the host-owned boundary after the equals remain unchanged.
        /// </summary>
        /// <example>At name baseline 0 with default options:
        /// <code>
        /// // Before:
        /// using Text
        ///         =
        ///     System.String;
        /// // After:
        /// using Text =
        ///     System.String;
        /// // Before (an authored leading equals keeps its target):
        /// using Text
        ///
        ///         = System.String;
        /// // After:
        /// using Text
        ///     = System.String;
        /// // Before and after (unchanged: inline spacing is preserved):
        /// using Text  =  System.String;
        /// </code></example>
        internal (NameEqualsSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (NameEqualsSyntax joinedNode, bool joined) = node.JoinLoneEquals(cancellationToken);

            if (joined)
            {
                return (joinedNode, true);
            }

            return node.ReformatBoundaries(
                [node.Name, node.EqualsToken],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this name/equals pair stays multiline after its own formatting:
        /// a separated equals that cannot join its name.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: using Text
        /// //            = System.String;
        /// // Result: true; code follows the equals, so it stays separated.
        /// // Input: using Text
        /// //            =
        /// //            System.String;
        /// // Result: false; the lone equals joins the name.
        /// </code></example>
        internal bool WillBeMultiline(CancellationToken cancellationToken) =>
            node.HasMultilineSpan(cancellationToken) && !node.JoinLoneEquals(cancellationToken).Changed;

        /// <summary>
        /// Joins an equals with nothing but comments after it on its line to the name with one space,
        /// when the name/equals boundary is whitespace-only. Uses only the equals' own trailing trivia
        /// to detect following code; protective trivia before the equals leaves it unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// Name
        ///     = // reason
        /// // After (Changed = true):
        /// Name = // reason
        /// // Before and after (unchanged: a comment protects the name boundary):
        /// Name // keep
        ///     =
        /// </code></example>
        private (NameEqualsSyntax Node, bool Changed) JoinLoneEquals(CancellationToken cancellationToken)
        {
            SyntaxToken nameToken = node.Name.GetLastToken();
            SyntaxToken equalsToken = node.EqualsToken;

            if (!equalsToken.TrailingTrivia.Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia)))
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                nameToken.JoinWhitespaceOnlyBoundary(
                    equalsToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return joined
                ? (
                    node.ReplaceTokens(
                        [nameToken, equalsToken],
                        (original, _) =>
                            original == nameToken
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }
    }

    extension(NameEqualsSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this name equals's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// A  =
        /// // After:
        /// A =
        /// ]]></code></example>
        internal (NameEqualsSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this name equals's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Name) => InlineSeparator.Space,
                _ => null
            };
    }
}

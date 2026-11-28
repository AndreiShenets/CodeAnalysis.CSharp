using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AnonymousObjectMemberDeclaratorSyntaxExtensions
{
    extension(AnonymousObjectMemberDeclaratorSyntax node)
    {
        /// <summary>
        /// Formats only the name-equals / expression boundary at member baseline B, after the creation places the
        /// member's start. After a trailing equals, a separated expression starts at B + 1, and an inline
        /// expression moves there when it is or will become multiline, or when the equals line exceeds the
        /// maximum width after a name wider than one indentation level. After a leading equals (the name/equals
        /// pair stays separated), a lone equals joins the expression with one space at a whitespace-only boundary;
        /// otherwise a separated expression starts at B + 2. Gaps are removed and comments kept. Inline spacing,
        /// the name/equals interior and the expression's interior stay unchanged. Inferred members have no
        /// owned boundary.
        /// </summary>
        /// <example>At member baseline 3 and max_line_length = 45:
        /// <code>
        /// // Before:
        ///             Name = "A deliberately long value"
        /// // After:
        ///             Name =
        ///                 "A deliberately long value"
        /// // Before:
        ///             Value // keep
        ///                 =
        ///
        ///       1
        /// // After:
        ///             Value // keep
        ///                 = 1
        /// // Before and after (unchanged: "Id =" is a narrow left part):
        ///             Id = "A deliberately long value"
        /// // Before and after (unchanged: the authored leading equals keeps its expression):
        ///             Name
        ///                 = "A deliberately long value"
        /// </code></example>
        internal (AnonymousObjectMemberDeclaratorSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.NameEquals is not { } nameEquals)
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);

            if (nameEquals.WillBeMultiline(cancellationToken))
            {
                (AnonymousObjectMemberDeclaratorSyntax joinedNode, bool joined) =
                    node.JoinLoneEqualsToExpression(cancellationToken);

                (AnonymousObjectMemberDeclaratorSyntax result, bool changed) =
                    joinedNode.ReformatBoundaries(
                        [joinedNode.NameEquals!, joinedNode.Expression],
                        BoundaryLayout.Structural(indentCount + 2, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                return (result, joined || changed);
            }

            return node.ReformatBoundaries(
                [nameEquals, node.Expression],
                BoundaryLayout.Structural(
                    indentCount + 1,
                    breakRequired: node.WillBreakAfterEquals(options, indentationWalker, cancellationToken)
                ),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this member will be multiline after its own formatting at its current position:
        /// it already spans lines, its expression will become multiline, or its expression will move below a
        /// trailing equals. Read-only; inferred members answer from their expression.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: Inner = new { A = 1, B = 2, C = 3, D = 4 }
        /// // Result: true; the expression will expand.
        /// // Input: Name = 1
        /// // Result: false at default width.
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.WillBreakAfterEquals(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tests whether an inline expression after a single-line trailing name/equals pair must start a line:
        /// it is or will become multiline, or the equals line exceeds the maximum width while the equals has only
        /// whitespace after it and the code before the expression is wider than one indentation level.
        /// </summary>
        /// <example>At member baseline 3 and max_line_length = 43:
        /// <code>
        /// // Name = "A deliberately long value"   → true
        /// // Id = "A deliberately long value"     → false; "Id =" is a narrow left part
        /// // Text = @"first
        /// // exact second line"                   → true; the expression is multiline
        /// </code></example>
        private bool WillBreakAfterEquals(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (node.NameEquals is not { } nameEquals
                || nameEquals.WillBeMultiline(cancellationToken)
                || !nameEquals.EqualsToken.Span.ConnectsOnTheSameLineWith(
                    node.Expression.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                )
            )
            {
                return false;
            }

            return node.Expression.HasMultilineSpan(cancellationToken)
                || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                || (
                    nameEquals.EqualsToken.TrailingTrivia.All(
                        static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    )
                    && !indentationWalker.FollowsNarrowLeftPart(node, node, node.Expression.GetFirstToken(), options)
                    && indentationWalker.IsMaxLineLengthExceeded(node, node, nameEquals.EqualsToken, options)
                );
        }

        /// <summary>
        /// Joins the expression to a leading equals that has nothing but comments after it on its line, with one
        /// space, when that boundary is whitespace-only. The caller establishes that the equals leads its line.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// Value // keep
        ///     =
        ///
        ///         1
        /// // After (Changed = true):
        /// Value // keep
        ///     = 1
        /// // Before and after (unchanged: a comment follows the equals):
        /// Value // keep
        ///     = // reason
        ///         1
        /// </code></example>
        private (AnonymousObjectMemberDeclaratorSyntax Node, bool Changed) JoinLoneEqualsToExpression(
            CancellationToken cancellationToken
        )
        {
            SyntaxToken equalsToken = node.NameEquals!.EqualsToken;
            SyntaxToken expressionStart = node.Expression.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                equalsToken.JoinWhitespaceOnlyBoundary(
                    expressionStart,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return joined
                ? (
                    node.ReplaceTokens(
                        [equalsToken, expressionStart],
                        (original, _) =>
                            original == equalsToken
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }
    }

    extension(AnonymousObjectMemberDeclaratorSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this anonymous object member declarator's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// A =  1
        /// // After:
        /// A = 1
        /// ]]></code></example>
        internal (AnonymousObjectMemberDeclaratorSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this anonymous object member declarator's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NameEquals) => InlineSeparator.Space,
                _ => null
            };
    }
}

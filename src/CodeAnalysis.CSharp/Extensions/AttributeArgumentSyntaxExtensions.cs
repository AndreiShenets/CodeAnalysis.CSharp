using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AttributeArgumentSyntaxExtensions
{
    extension(AttributeArgumentSyntax node)
    {
        /// <summary>
        /// Formats the boundary after an attribute argument's name. After <c>name:</c>, authored breaks stay with the
        /// separated value flat at the argument baseline + 1, and a value that will be multiline moves there. After
        /// <c>Name =</c>, as an anonymous-object member: following a trailing equals, a separated value starts at
        /// baseline + 1, and an inline value moves there when it will be multiline or the equals line exceeds the
        /// maximum width; following a leading equals, a lone equals joins its value with one space, and a separated
        /// value starts at baseline + 2. Gaps are removed and comments kept. Positional arguments have no owned
        /// boundary. The list places the argument; the name and value interiors stay with their owners.
        /// </summary>
        /// <example>At argument baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             message:
        ///                     "x"
        /// // After (Changed = true):
        ///             message:
        ///                 "x"
        /// // Before:
        ///             DiagnosticId =
        ///                     "A"
        /// // After (Changed = true):
        ///             DiagnosticId =
        ///                 "A"
        /// </code></example>
        internal (AttributeArgumentSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            if (node.NameColon is { } nameColon)
            {
                return node.ReformatBoundaries(
                    [nameColon, node.Expression],
                    BoundaryLayout.Structural(
                        indentCount + 1,
                        breakRequired: node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );
            }

            if (node.NameEquals is not { } nameEquals)
            {
                return (node, false);
            }

            if (nameEquals.WillBeMultiline(cancellationToken))
            {
                (AttributeArgumentSyntax joinedNode, bool joined) = node.JoinLoneEqualsToExpression(cancellationToken);

                (AttributeArgumentSyntax result, bool changed) =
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
        /// Predicts whether this argument will be multiline after formatting: its span already is, its value will be,
        /// or the value will move below a trailing equals.
        /// </summary>
        /// <example><c>DiagnosticId = "A"</c> within the limit: false. <c>message:</c> / <c>"x"</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.WillBreakAfterEquals(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Decides whether an inline value after a trailing equals moves to the argument baseline + 1: it will be
        /// multiline after its own formatting, or the equals line exceeds the maximum width after a name wider than one indentation level.
        /// </summary>
        /// <example><c>DiagnosticId = "A"</c> within the limit: false. A trailing <c>=</c> already followed by a
        /// break: false.</example>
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

            // A break inside the value that its owners will join does not count.
            return node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                || (
                    nameEquals.EqualsToken.TrailingTrivia.All(
                        static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    )
                    && !indentationWalker.FollowsNarrowLeftPart(node, node, node.Expression.GetFirstToken(), options)
                    && indentationWalker.IsMaxLineLengthExceeded(node, node, nameEquals.EqualsToken, options)
                );
        }

        /// <summary>
        /// Joins a lone leading equals with its value at a whitespace-only boundary, using one space.
        /// </summary>
        /// <example><c>Name</c> / <c>=</c> / <c>"u"</c>: the equals / value break joins to <c>= "u"</c>.</example>
        private (AttributeArgumentSyntax Node, bool Changed) JoinLoneEqualsToExpression(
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

    extension(AttributeArgumentSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this attribute argument's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// message:"x"
        /// // After:
        /// message: "x"
        /// ]]></code></example>
        internal (AttributeArgumentSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this attribute argument's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NameEquals) => InlineSeparator.Space,
                _ when left.Is(node.NameColon) => InlineSeparator.Space,
                _ => null
            };
    }
}

using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PrefixUnaryExpressionSyntaxExtensions
{
    extension(PrefixUnaryExpressionSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break between the operator and its operand with the operator separator (one space
        /// only where joining would change the tokens); protective trivia keeps the operand on its own line at the
        /// prefix unary expression's baseline + 1 with structural gaps removed. No width-driven break is selected.
        /// The containing owner places the node; both parts keep their interiors.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         n = -
        ///             n;
        /// // After (Changed = true):
        ///         n = -n;
        /// // Before:
        ///         return * // keep
        ///         p;
        /// // After (Changed = true; the comment protects the separation):
        ///         return * // keep
        ///             p;
        /// </code></example>
        internal (PrefixUnaryExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatUnaryOperandBoundary(
                static current => (current.OperatorToken, current.Operand),
                node.GetOperatorSeparator(),
                indentationWalker.GetIndentCount(node),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this prefix unary expression will be multiline after formatting: protective trivia keeps
        /// its operand separated, or the operand will be multiline through its own formatting. A whitespace-only break
        /// joins.
        /// </summary>
        /// <example>A whitespace-separated break: false. A comment-protected break: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            ((SyntaxNodeOrToken)node.OperatorToken).StaysSeparatedFrom(node.Operand, cancellationToken)
            || node.Operand.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(PrefixUnaryExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this prefix unary expression's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// -  n
        /// -  -n
        /// // After:
        /// -n
        /// - -n
        /// ]]></code></example>
        internal (PrefixUnaryExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this prefix unary expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OperatorToken) => node.GetOperatorSeparator(),
                _ => null
            };

        /// <summary>
        /// Selects the separator after the operator: none, unless joining it with the operand's first token would
        /// lex as different tokens, which keeps one space so the program's meaning is unchanged.
        /// </summary>
        /// <example><code><![CDATA[
        /// !b, ~x, *&x, -1   // None
        /// - -x, + +x        // Space: "--x" and "++x" are increments
        /// - --x, + ++x      // Space: "---x" lexes as "-- -x"
        /// & &x              // Space: "&&" is one token
        /// ]]></code></example>
        private InlineSeparator GetOperatorSeparator()
        {
            SyntaxToken operand = node.Operand.GetFirstToken();

            SyntaxToken[] joined =
                SyntaxFactory.ParseTokens(node.OperatorToken.Text + operand.Text)
                    .Where(static token => !token.IsKind(SyntaxKind.EndOfFileToken))
                    .ToArray();

            bool lexesUnchanged =
                joined.Length == 2
                && joined[0].IsKind(node.OperatorToken.Kind())
                && joined[1].IsKind(operand.Kind());

            return lexesUnchanged
                ? InlineSeparator.None
                : InlineSeparator.Space;
        }
    }
}

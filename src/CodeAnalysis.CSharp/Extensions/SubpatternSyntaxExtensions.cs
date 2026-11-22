using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SubpatternSyntaxExtensions
{
    extension(SubpatternSyntax node)
    {
        /// <summary>
        /// Formats the boundary between a subpattern's <c>Name:</c> or <c>Inner.Name:</c> and its pattern at the
        /// subpattern baseline B. A colon directly followed by the pattern gets one space; a whitespace-only break
        /// joins with one space, so a multiline pattern opens on the colon line. Protective trivia keeps the
        /// pattern on its own line at B + 1, without gaps. Other inline spacing is preserved. The clause places the
        /// subpattern; name and pattern interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 4 with four-space indentation:
        /// <code>
        /// // Before:
        ///                 A:1
        /// // After:
        ///                 A: 1
        /// // Before:
        ///                 Inner:
        ///
        ///                     { A: 2 }
        /// // After:
        ///                 Inner: { A: 2 }
        /// // Before and after (unchanged: the comment protects the break):
        ///                 A: // keep
        ///                     3
        /// </code></example>
        internal (SubpatternSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ExpressionColon is not { } expressionColon)
            {
                return (node, false);
            }

            SyntaxToken colon = expressionColon.ColonToken;
            SyntaxToken patternStart = node.Pattern.GetFirstToken();

            SubpatternSyntax result = node;
            bool changed = false;

            if (!colon.HasTrailingTrivia && !patternStart.HasLeadingTrivia)
            {
                result = node.ReplaceToken(colon, colon.WithTrailingTrivia(SyntaxFactory.Space));
                changed = true;
            }
            else
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                    colon.JoinWhitespaceOnlyBoundary(
                        node.Pattern,
                        SyntaxFactory.TriviaList(SyntaxFactory.Space),
                        cancellationToken
                    );

                if (joined)
                {
                    result =
                        node.ReplaceTokens(
                            [colon, patternStart],
                            (original, _) =>
                                original == colon
                                    ? original.WithTrailingTrivia(trailing)
                                    : original.WithLeadingTrivia(leading)
                        );

                    changed = true;
                }
            }

            (result, bool placed) =
                result.ReformatBoundaries(
                    [(SyntaxNodeOrToken)result.ExpressionColon, result.Pattern],
                    BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || placed);
        }

        /// <summary>
        /// Predicts whether this subpattern will be multiline after formatting: its name spans lines, protective
        /// trivia keeps its pattern below the colon, or the pattern will be multiline through its own formatting.
        /// A whitespace-only break joins. Read-only.
        /// </summary>
        /// <example>
        /// <c>A: 1</c> and a whitespace-separated <c>A:</c> / <c>1</c>: false. <c>A: // keep</c> / <c>1</c>: true.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (node.ExpressionColon is not { } expressionColon)
            {
                return node.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken);
            }

            bool separated =
                !expressionColon.ColonToken.Span.ConnectsOnTheSameLineWith(
                    node.Pattern.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            (_, _, bool joinable) =
                expressionColon.ColonToken.JoinWhitespaceOnlyBoundary(
                    node.Pattern,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return expressionColon.WillBeMultiline(options, indentationWalker, cancellationToken)
                || (separated && !joinable)
                || node.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken);
        }
    }

    extension(SubpatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this subpattern's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// X:  2
        /// // After:
        /// X: 2
        /// ]]></code></example>
        internal (SubpatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this subpattern's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NameColon) => InlineSeparator.Space,
                _ when left.Is(node.ExpressionColon) => InlineSeparator.Space,
                _ => null
            };
    }
}

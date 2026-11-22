using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class YieldStatementSyntaxExtensions
{
    extension(YieldStatementSyntax node)
    {
        /// <summary>
        /// Formats <c>yield return</c> and <c>yield break</c>. Joins a whitespace-only break before <c>;</c> with
        /// no space, places a separated <c>return</c>/<c>break</c> keyword and a separated <c>yield return</c>
        /// value at one flat statement baseline +1, and a protected standalone <c>;</c> at the statement baseline,
        /// removing structural gaps. Preserves authored keyword and value separation and inline spacing;
        /// <c>yield break</c> has no value. No width-driven break is selected. The containing owner places the
        /// statement; the value keeps its interior.
        /// </summary>
        /// <example>At statement baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         yield
        ///
        ///   return
        ///                 1
        ///                 ;
        /// // After:
        ///         yield
        ///             return
        ///             1;
        /// // Before:
        ///         yield break // keep
        ///                 ;
        /// // After (the comment protects the terminator):
        ///         yield break // keep
        ///         ;
        /// // Before and after (unchanged):
        ///         yield  return  1  ;
        /// </code></example>
        internal (YieldStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            SyntaxToken semicolon = node.SemicolonToken;
            SyntaxToken preceding = semicolon.GetPreviousToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                preceding.JoinWhitespaceOnlyBoundary(semicolon, default, cancellationToken);

            YieldStatementSyntax result = node;

            if (joined)
            {
                result =
                    node.ReplaceTokens(
                        [preceding, semicolon],
                        (original, _) =>
                            original == preceding
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

            List<SyntaxNodeOrToken> parts = [result.YieldKeyword, result.ReturnOrBreakKeyword];

            if (result.Expression is { } expression)
            {
                parts.Add(expression);
            }

            (result, bool partsChanged) =
                result.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            SyntaxNodeOrToken last =
                result.Expression is { } current
                    ? current
                    : result.ReturnOrBreakKeyword;

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [last, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || partsChanged || terminatorChanged);
        }
    }

    extension(YieldStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this yield statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// yield  return  1 ;
        /// // After:
        /// yield return 1;
        /// ]]></code></example>
        internal (YieldStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this yield statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.YieldKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when right.Is(node.Expression) => InlineSeparator.Space,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ => null
            };
    }
}

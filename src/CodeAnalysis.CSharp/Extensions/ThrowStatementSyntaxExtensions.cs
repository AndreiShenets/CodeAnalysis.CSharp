using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ThrowStatementSyntaxExtensions
{
    extension(ThrowStatementSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break before <c>;</c> with no space, places a separated value at the statement
        /// baseline +1 and a protected standalone <c>;</c> at the statement baseline, removing structural gaps.
        /// Preserves authored keyword/value separation and inline spacing; a rethrow has no value. No width-driven
        /// break is selected: <c>throw</c> leads its value. The containing owner places the statement; the value
        /// keeps its interior.
        /// </summary>
        /// <example>At statement baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         throw
        ///
        ///                 new System.InvalidOperationException()
        ///                 ;
        /// // After:
        ///         throw
        ///             new System.InvalidOperationException();
        /// // Before:
        ///         throw
        ///             ;
        /// // After:
        ///         throw;
        /// // Before and after (unchanged: the comment protects the terminator):
        ///         throw e // keep
        ///         ;
        /// </code></example>
        internal (ThrowStatementSyntax Node, bool Changed) ReformatLayout(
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

            ThrowStatementSyntax result = node;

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

            List<SyntaxNodeOrToken> parts = [result.ThrowKeyword];

            if (result.Expression is { } expression)
            {
                parts.Add(expression);
            }

            (result, bool valueChanged) =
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
                    : result.ThrowKeyword;

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [last, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || valueChanged || terminatorChanged);
        }
    }

    extension(ThrowStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this throw statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// throw  (error) ;
        /// // After:
        /// throw (error);
        /// ]]></code></example>
        internal (ThrowStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this throw statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when right.Is(node.Expression) => InlineSeparator.Space,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ => null
            };
    }
}

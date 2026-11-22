using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ExpressionStatementSyntaxExtensions
{
    extension(ExpressionStatementSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only expression/semicolon break with no separator, then normalizes
        /// the remaining boundary at the supplied statement baseline. Protective trivia prevents joining;
        /// standalone guarding comments precede the semicolon at that same baseline.
        /// The containing owner places the statement; expression interiors and inline spacing stay unchanged.
        /// No expression width reductions are performed, and missing terminators are left untouched.
        /// </summary>
        /// <example>At statement baseline 2 with default options:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         System.Console.WriteLine()
        ///                 ;
        ///
        ///         System.Console.WriteLine() // keep
        ///                 /* terminator */ ;
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         System.Console.WriteLine();
        ///
        ///         System.Console.WriteLine() // keep
        ///         /* terminator */
        ///         ;
        ///     }
        /// }
        /// </code>
        /// An already-inline <c>System.Console.WriteLine()  ;</c> is unchanged, as is an already
        /// separated guarded semicolon at the supplied baseline.
        /// </example>
        internal (ExpressionStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            if (node.SemicolonToken.IsMissing)
            {
                return (node, false);
            }

            SyntaxToken expressionEnd = node.Expression.GetLastToken();
            SyntaxToken semicolon = node.SemicolonToken;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                expressionEnd.JoinWhitespaceOnlyBoundary(semicolon, default, cancellationToken);

            ExpressionStatementSyntax result =
                joined
                    ? node.ReplaceTokens(
                        [expressionEnd, semicolon],
                        (original, _) =>
                            original == expressionEnd
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    )
                    : node;

            (result, bool boundaryChanged) =
                result.ReformatBoundaries(
                    [result.Expression, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || boundaryChanged);
        }
    }

    extension(ExpressionStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this expression statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// M() ;
        /// // After:
        /// M();
        /// ]]></code></example>
        internal (ExpressionStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this expression statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ => null
            };
    }
}

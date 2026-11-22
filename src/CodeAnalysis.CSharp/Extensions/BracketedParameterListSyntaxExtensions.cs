using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BracketedParameterListSyntaxExtensions
{
    extension(BracketedParameterListSyntax node)
    {
        /// <summary>
        /// Joins selected parameter/comma boundaries, then normalizes authored multiline lists (a break remains after
        /// the parameters' own formatting) or chops a compact list whose current opener line exceeds the limit. Entry
        /// starts use the opener baseline +1; the closer uses the opener baseline. Preserves parameter interiors,
        /// inline spacing and both exterior boundaries.
        /// Read-only walker measurement retains the current parent placement without formatting the indexer.
        /// </summary>
        /// <example>At baseline 1, with default indentation and max_line_length = 30:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int this[int first, int second] =&gt; 0;
        /// }
        /// // After this operation alone (the indexer owns arrow placement):
        /// class C
        /// {
        ///     public int this[
        ///         int first,
        ///         int second
        ///     ] =&gt; 0;
        /// }
        /// </code></example>
        internal (BracketedParameterListSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Parameters.Count == 0)
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);
            bool authoredMultiline =
                node.IsAuthoredMultiline(
                    node.OpenBracketToken,
                    node.Parameters.GetWithSeparators(),
                    node.CloseBracketToken,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (BracketedParameterListSyntax result, bool joined) = node.JoinCommaBoundaries(cancellationToken);

            (result, bool normalized) =
                result.ReformatInterior(options, indentCount, authoredMultiline, newLine, cancellationToken);

            bool widthChanged = false;

            if (!authoredMultiline
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
            )
            {
                (result, widthChanged) =
                    result.ReformatInterior(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, joined || normalized || widthChanged);
        }

        /// <summary>
        /// Tests whether independent chopping of this compact nonempty list leaves a fitting prefix through '['.
        /// Uses the supplied declaration context and structural line indentation. Protected opener trivia and
        /// multiline or detached lists do not supply this reduction. Generates no child layout or formatting request.
        /// </summary>
        /// <example>At baseline 1 with max_line_length = 30:
        /// <code>
        /// // true: the prefix through '[' fits:
        ///     public int this[int first, int second] =&gt; 0;
        /// // false: the retained prefix is itself too long:
        ///     public System.Collections.IList this[int first, int second] =&gt; null;
        /// </code></example>
        internal bool FitsAfterParameterChopping(
            SyntaxNode context,
            SyntaxToken tokenOnLine,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (node.Parameters.Count == 0
                || !node.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
                || !tokenOnLine.Span.ConnectsOnTheSameLineWith(
                    node.OpenBracketToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                || node.OpenBracketToken.TrailingTrivia.Any(static trivia =>
                    !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                )
            )
            {
                return false;
            }

            return !context.IsMaxLineLengthExceeded(
                options,
                tokenOnLine,
                indentCount,
                node.OpenBracketToken,
                cancellationToken
            );
        }

        /// <summary>
        /// Normalizes only bracket/direct-entry/comma boundaries in the selected compact or chopped shape.
        /// Standalone closer comments use the entry level. The indexer owns the opener's exterior attachment.
        /// </summary>
        /// <example>At baseline 1 with expanded = true:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int this[int first,
        /// long second] =&gt; 0;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int this[
        ///         int first,
        ///         long second
        ///     ] =&gt; 0;
        /// }
        /// </code></example>
        private (BracketedParameterListSyntax Node, bool Changed) ReformatInterior(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatSeparatedListBoundaries(
                node.OpenBracketToken,
                node.Parameters.GetWithSeparators(),
                node.CloseBracketToken,
                options,
                indentCount,
                expanded,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Joins whitespace-only parameter/comma boundaries without a separator. Non-whitespace guards retain
        /// their separation; parameter interiors, comma trailing trivia and the opener/closer exteriors survive.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int this[
        ///         int first
        ///         , int second
        ///     ] =&gt; 0;
        /// }
        /// // After this operation only:
        /// class C
        /// {
        ///     int this[
        ///         int first, int second
        ///     ] =&gt; 0;
        /// }
        /// // Before and After (unchanged: the comment guards separation):
        /// class C
        /// {
        ///     int this[
        ///         int first /* key */
        ///         , int second
        ///     ] =&gt; 0;
        /// }
        /// </code></example>
        private (BracketedParameterListSyntax Node, bool Changed) JoinCommaBoundaries(
            CancellationToken cancellationToken
        )
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Parameters.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Parameters[index].GetLastToken();
                SyntaxToken comma = node.Parameters.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(BracketedParameterListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this bracketed parameter list's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [ int i ,  int j ]
        /// // After:
        /// [int i, int j]
        /// ]]></code></example>
        internal (BracketedParameterListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this bracketed parameter list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.IsIn(node.Parameters) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
                _ => null
            };
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BracketedArgumentListSyntaxExtensions
{
    extension(BracketedArgumentListSyntax node)
    {
        /// <summary>
        /// Applies the argument-list profile to a bracket list in every host (element access, element binding,
        /// implicit element access and fixed-size buffer declarators): joins whitespace-only entry / comma breaks,
        /// normalizes owned boundaries at the opener baseline, and chops a nonempty list for authored multiline
        /// shape, a multiline argument, a chain hop's nested call chain, or an overlong line.
        /// </summary>
        /// <remarks>Preserves host placement of <c>[</c>, argument interiors and already-inline spacing.</remarks>
        /// <example>With default indentation and max_line_length = 34:
        /// <code>
        /// // Before:
        ///         return grid[first, second];
        /// // After:
        ///         return grid[
        ///             first,
        ///             second
        ///         ];
        /// </code></example>
        internal (BracketedArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool authoredMultiline =
                node.IsAuthoredMultiline(
                    node.OpenBracketToken,
                    node.Arguments.GetWithSeparators(),
                    node.CloseBracketToken,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (BracketedArgumentListSyntax result, bool normalized) =
                node.Reformat(options, indentCount, authoredMultiline, newLine, cancellationToken);

            bool widthChanged = false;

            if (!authoredMultiline
                && node.WillChop(result, options, indentationWalker, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.Reformat(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this list will be multiline after its own formatting at its current position: it already
        /// spans lines, or it will chop. Read-only.
        /// </summary>
        /// <example><c>grid[first, second]</c> at default width returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.OpenBracketToken,
                node.Arguments.GetWithSeparators(),
                node.CloseBracketToken,
                options,
                indentationWalker,
                cancellationToken
            )
            || node.WillChop(node, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Decides chopping of a nonempty compact list with the argument-list triggers: a multiline argument, a
        /// chain hop's list holding an argument chain of at least two call segments, or an overlong line, measured
        /// on the list's own hop line in an expanding call chain.
        /// </summary>
        /// <example><c>.FilterBy(value)[other.FilterBy(value).OrderBy(value)]</c> returns true.</example>
        private bool WillChop(
            BracketedArgumentListSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (candidate.Arguments.Count == 0)
            {
                return false;
            }

            if (node.Arguments.Any(argument => argument.WillBeMultiline(options, indentationWalker, cancellationToken)))
            {
                return true;
            }

            SyntaxNode contextual = indentationWalker.GetInContext(node, candidate);
            AccessChain? chain = contextual.GetAttachedAccessChain();

            if (chain?.HasNestedCallChain(contextual) == true)
            {
                return true;
            }

            return chain?.IsBlockLineExceeded(contextual, options, indentationWalker, cancellationToken)
                ?? indentationWalker.IsMaxLineLengthExceeded(node, candidate, options);
        }

        /// <summary>
        /// Normalizes argument, comma and closer boundaries at the supplied opener baseline, with optional chopping.
        /// </summary>
        /// <example>At opener level 3:
        /// <code>
        /// // Before:
        ///             grid[first,
        ///         second]
        /// // After:
        ///             grid[
        ///                 first,
        ///                 second
        ///             ]
        /// </code></example>
        private (BracketedArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (BracketedArgumentListSyntax result, bool joined) = node.JoinOwnedBoundaries(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBracketToken,
                    result.Arguments.GetWithSeparators(),
                    result.CloseBracketToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Selects argument / comma boundaries for whitespace-only joining without separators. Changes boundary
        /// trivia only; comments protect separated commas.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// grid[
        ///     0
        ///     , 1
        /// ]
        /// // After this operation only:
        /// grid[
        ///     0, 1
        /// ]
        /// </code></example>
        private (BracketedArgumentListSyntax Node, bool Changed) JoinOwnedBoundaries(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Arguments.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Arguments[index].GetLastToken();
                SyntaxToken separator = node.Arguments.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(separator, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[separator] = separator.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(BracketedArgumentListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this bracketed argument list's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [ 0 ,  1 ]
        /// // After:
        /// [0, 1]
        /// ]]></code></example>
        internal (BracketedArgumentListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this bracketed argument list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.IsIn(node.Arguments) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Arguments) => InlineSeparator.Space,
                _ => null
            };
    }
}

using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InterpolationSyntaxExtensions
{
    extension(InterpolationSyntax node)
    {
        /// <summary>
        /// Gives a multiline interpolation its canonical shape: the expression starts its own line at the string's
        /// baseline + 1, an alignment comma trails the expression and its value starts its own line at the same
        /// level, and <c>}</c> starts its own line at the string's baseline. Applies when the interpolation is
        /// multiline or its expression or alignment value will be; removes structural gaps there. A format clause
        /// runs up to <c>}</c>, so <c>}</c> then stays directly after the format text. Single-line interpolations
        /// keep their layout; only their inline spacing is normalized, and no width-driven break is selected.
        /// Literal text and the expression's interior stay unchanged.
        /// </summary>
        /// <example>At string baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             $"Value {items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First(),10} end";
        /// // After (the chain then expands through its own visit):
        ///             $"Value {
        ///                 items.Where(x => x > 0)
        ///                     .Select(x => x * 2)
        ///                     .OrderBy(x => x)
        ///                     .First(),
        ///                 10
        ///             } end";
        /// // Before:
        ///             $"Value {items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First():N0} end";
        /// // After:
        ///             $"Value {
        ///                 items.Where(x => x > 0)
        ///                     .Select(x => x * 2)
        ///                     .OrderBy(x => x)
        ///                     .First():N0} end";
        /// // Before and after (unchanged):
        ///             $"Value {name,10} end";
        /// </code></example>
        internal (InterpolationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.WillBeMultiline(options, indentationWalker, cancellationToken))
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);

            (InterpolationSyntax result, bool commaJoined) = node.JoinAlignmentComma(cancellationToken);

            (result, bool entriesChanged) =
                result.ReformatBoundaries(
                    [result.OpenBraceToken, result.Expression],
                    BoundaryLayout.Attached(indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            if (result.AlignmentClause is { } guardedAlignment)
            {
                // A comment-guarded comma keeps its line at the entry level, without a gap.
                (result, bool commaChanged) =
                    result.ReformatBoundaries(
                        [result.Expression, guardedAlignment],
                        BoundaryLayout.Attached(indentCount + 1, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                entriesChanged |= commaChanged;
            }

            if (result.AlignmentClause is { } alignment)
            {
                (result, bool valueChanged) =
                    result.ReformatBoundaries(
                        [alignment.CommaToken, alignment.Value],
                        BoundaryLayout.Attached(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                entriesChanged |= valueChanged;
            }

            if (result.FormatClause is not null)
            {
                return (result, commaJoined || entriesChanged);
            }

            SyntaxNode last = result.AlignmentClause?.Value ?? result.Expression;

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [last, result.CloseBraceToken],
                    BoundaryLayout.Attached(indentCount, breakRequired: true)
                        .WithCommentIndent(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, commaJoined || entriesChanged || closerChanged);
        }

        /// <summary>
        /// Predicts whether this interpolation will be multiline after formatting: it is multiline now, or its
        /// expression or alignment clause will be multiline through its own formatting.
        /// </summary>
        /// <example>
        /// <c>{name,10}</c> at default width: false. <c>{items.Where(x =&gt; x &gt; 0).Select(x =&gt; x * 2)
        /// .OrderBy(x =&gt; x).First()}</c>: true, the chain expands.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.AlignmentClause?.WillBeMultiline(options, indentationWalker, cancellationToken) == true;

        /// <summary>
        /// Joins a whitespace-only break before the alignment comma without a separator; a comment keeps it.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// {name
        ///     ,10}
        /// // After this operation only:
        /// {name,10}
        /// </code></example>
        private (InterpolationSyntax Node, bool Changed) JoinAlignmentComma(CancellationToken cancellationToken)
        {
            if (node.AlignmentClause is not { } alignment)
            {
                return (node, false);
            }

            SyntaxToken previous = node.Expression.GetLastToken();
            SyntaxToken comma = alignment.CommaToken;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

            if (!changed)
            {
                return (node, false);
            }

            Dictionary<SyntaxToken, SyntaxToken> replacements =
                new()
                {
                    [previous] = previous.WithTrailingTrivia(trailing),
                    [comma] = comma.WithLeadingTrivia(leading)
                };

            return (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(InterpolationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this interpolation's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// { n ,5 :D2 }
        /// // After (the space before } belongs to the format text):
        /// {n,5:D2 }
        /// ]]></code></example>
        internal (InterpolationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this interpolation's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.None,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when left.Is(node.AlignmentClause) => InlineSeparator.None,
                _ when left.Is(node.FormatClause) => InlineSeparator.None,
                _ => null
            };
    }
}

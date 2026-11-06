using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class HeaderPartWidthExtensions
{
    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Moves inline header prefix parts after the first to the continuation baseline, right to left,
        /// one part per step while that part's line still exceeds width; the first part never moves.
        /// The caller supplies the prefix tokens (modifiers, then keywords) in source order and the name token.
        /// A part sharing the name's line stays: the name and later reductions, such as parameter chopping, come
        /// first. Only prefix boundaries change; already-separated parts and later header parts keep their placement.
        /// </summary>
        /// <example>At baseline 0, continuation 1 and max_line_length = 24:
        /// <code><![CDATA[
        /// // Before:
        /// public abstract partial class
        ///     ExceptionallyLongName;
        /// // After (partial line fits, so abstract stays):
        /// public abstract partial
        ///     class
        ///     ExceptionallyLongName;
        /// // Before (authored break; class stays with the fitting name line):
        /// public abstract partial
        ///     class C;
        /// // After:
        /// public abstract
        ///     partial
        ///     class C;
        /// ]]></code></example>
        internal (TNode Node, bool Changed) ReformatHeaderPrefixForWidth(
            Func<TNode, IReadOnlyList<SyntaxToken>> getPrefix,
            Func<TNode, SyntaxToken> getName,
            uint continuationIndentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            TNode result = node;
            bool changed = false;

            for (int index = getPrefix(result).Count - 1; index > 0; index--)
            {
                IReadOnlyList<SyntaxToken> prefix = getPrefix(result);
                SyntaxToken previous = prefix[index - 1];
                SyntaxToken part = prefix[index];

                if (!previous.Span.ConnectsOnTheSameLineWith(part.Span, result.SyntaxTree, cancellationToken)
                    || part.Span.ConnectsOnTheSameLineWith(getName(result).Span, result.SyntaxTree, cancellationToken)
                    || !result.IsMaxLineLengthExceeded(options, part, cancellationToken)
                )
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [previous, part],
                        BoundaryLayout.Structural(continuationIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed = true;
            }

            return (result, changed);
        }
    }
}

using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BaseListSyntaxExtensions
{
    extension(BaseListSyntax node)
    {
        /// <summary>
        /// Normalizes colon/entry/comma boundaries at the declaration's flat continuation level.
        /// Preserves the colon start, final exterior trivia, standalone commas, and entry interiors.
        /// </summary>
        /// <example>At declaration level zero with default options:
        /// <code>
        /// // Before:
        /// class C :
        ///     IFirst, ISecond { }
        /// // After (base-list boundaries only):
        /// class C :
        ///     IFirst,
        ///     ISecond { }
        /// // Before (leading colon, whitespace-only join):
        /// class C
        ///     :
        ///     IFirst, ISecond { }
        /// // After:
        /// class C
        ///     : IFirst, ISecond { }
        /// // Before (a comment guards the join):
        /// class C
        ///     : // guard
        ///     IFirst { }
        /// // After (unchanged, Changed = false):
        /// class C
        ///     : // guard
        ///     IFirst { }
        /// </code></example>
        internal (BaseListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint continuationIndentCount,
            bool leadingColon,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (node, bool joined) = node.JoinFirstBaseType(leadingColon, cancellationToken);
            bool expanded = expandForWidth || node.Types.Count > 2 || node.Span.IsMultiline(node.SyntaxTree, cancellationToken);
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.ColonToken;
            bool first = true;

            // A single-token entry receives edits from both adjacent boundaries in the same snapshot.
            foreach (SyntaxNodeOrToken part in node.Types.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    previous.ReformatBoundaryTrivia(
                        part,
                        BoundaryLayout.Structural(continuationIndentCount, expanded && part.IsNode && !first),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (trailingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(previous, out SyntaxToken replacement) ? replacement : previous;
                    replacements[previous] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken token = part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();
                    SyntaxToken current = replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;
                    replacements[token] = current.WithLeadingTrivia(leading);
                }

                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
                first = false;
            }

            return replacements.Count == 0
                ? (node, joined)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>Joins a parent-identified leading colon to its first entry using one space; barriers and inline spacing survive.</summary>
        /// <example>
        /// <code>
        /// // Before:
        /// class C
        ///     :
        ///     B { }
        /// // After:
        /// class C
        ///     : B { }
        /// // Before (comment barrier):
        /// class C
        ///     : // guard
        ///     B { }
        /// // After (unchanged, Changed = false):
        /// class C
        ///     : // guard
        ///     B { }
        /// </code></example>
        internal (BaseListSyntax Node, bool Changed) JoinFirstBaseType(bool leadingColon, CancellationToken cancellationToken)
        {
            if (!leadingColon || node.Types.Count == 0)
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                node.ColonToken.JoinWhitespaceOnlyBoundary(
                    node.Types[0], SyntaxFactory.TriviaList(SyntaxFactory.Space), cancellationToken
                );

            return changed
                ? (
                    node.WithColonToken(node.ColonToken.WithTrailingTrivia(trailing))
                        .WithTypes(node.Types.Replace(node.Types[0], node.Types[0].WithLeadingTrivia(leading))),
                    true
                )
                : (node, false);
        }
    }
}

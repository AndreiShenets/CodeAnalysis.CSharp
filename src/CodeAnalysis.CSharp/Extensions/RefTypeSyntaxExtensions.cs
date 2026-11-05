using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RefTypeSyntaxExtensions
{
    extension(RefTypeSyntax node)
    {
        /// <summary>
        /// Normalizes only the ref/readonly and last-keyword/type boundaries at the host's continuation level.
        /// Preserves authored code-line separation, inline spacing, exterior trivia, and the underlying type's interior.
        /// </summary>
        /// <example>
        /// With four-space indentation and continuationIndentCount = 2, applying ref-type-owned boundaries only:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     ref
        ///
        /// readonly int M() { throw new System.Exception(); }
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     ref
        ///         readonly int M() { throw new System.Exception(); }
        /// }
        /// // Before and After (Changed = false; inline comments do not require separation):
        /// class C
        /// {
        ///     ref /* result */ readonly int M() { throw new System.Exception(); }
        /// }
        /// </code>
        /// </example>
        internal (RefTypeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            uint continuationIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool hasReadonly = node.ReadOnlyKeyword.RawKind != 0;
            SyntaxToken lastKeyword = hasReadonly ? node.ReadOnlyKeyword : node.RefKeyword;
            BoundaryLayout layout = BoundaryLayout.Structural(continuationIndentCount, breakRequired: false);

            (
                SyntaxTriviaList trailingTrivia,
                bool trailingChanged,
                SyntaxTriviaList leadingTrivia,
                bool leadingChanged
            ) =
                lastKeyword.ReformatBoundaryTrivia(node.Type, layout, options, newLine, cancellationToken);

            SyntaxToken refKeyword = node.RefKeyword;
            SyntaxToken readonlyKeyword = node.ReadOnlyKeyword;
            bool refBoundaryChanged = false;

            if (hasReadonly)
            {
                (
                    SyntaxTriviaList refTrailing,
                    bool refTrailingChanged,
                    SyntaxTriviaList readonlyLeading,
                    bool readonlyLeadingChanged
                ) =
                    refKeyword.ReformatBoundaryTrivia(readonlyKeyword, layout, options, newLine, cancellationToken);

                // Both scans use original positions; merge the two owned edges on the intermediate keyword.
                if (refTrailingChanged)
                {
                    refKeyword = refKeyword.WithTrailingTrivia(refTrailing);
                }

                if (readonlyLeadingChanged)
                {
                    readonlyKeyword = readonlyKeyword.WithLeadingTrivia(readonlyLeading);
                }

                if (trailingChanged)
                {
                    readonlyKeyword = readonlyKeyword.WithTrailingTrivia(trailingTrivia);
                }

                refBoundaryChanged = refTrailingChanged || readonlyLeadingChanged;
            }
            else if (trailingChanged)
            {
                refKeyword = refKeyword.WithTrailingTrivia(trailingTrivia);
            }

            bool changed = trailingChanged || leadingChanged || refBoundaryChanged;
            if (!changed)
            {
                return (node, false);
            }

            return (
                node.WithRefKeyword(refKeyword)
                    .WithReadOnlyKeyword(readonlyKeyword)
                    .WithType(
                        leadingChanged
                            ? node.Type.WithLeadingTrivia(leadingTrivia)
                            : node.Type
                    ),
                true
            );
        }
    }
}

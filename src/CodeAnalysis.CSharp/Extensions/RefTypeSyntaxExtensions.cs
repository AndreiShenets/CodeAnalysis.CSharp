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
        /// Normalizes the ref/readonly and last-keyword/type boundaries at the host's continuation level, then
        /// applies the ref type's own width reductions right to left: the underlying type moves below the
        /// keywords, then <c>readonly</c> moves below <c>ref</c>, each while its line is still over width.
        /// A multiline underlying type always starts its own line. When the ref type starts its host, a part after
        /// code not wider than one indentation level stays (<c>ref readonly</c> at four-space indentation).
        /// Preserves authored code-line separation, inline spacing, exterior trivia, and the underlying type's
        /// interior.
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
        ///     ref /* reference */ readonly int M() { throw new System.Exception(); }
        /// }
        /// </code>
        /// With max_line_length = 16, after the method moved its name and the whole ref type:
        /// <code>
        /// // Before:
        ///     public
        ///         ref readonly int
        ///         M();
        /// // After (Changed = true):
        ///     public
        ///         ref
        ///         readonly
        ///         int
        ///         M();
        /// </code>
        /// </example>
        internal (RefTypeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            uint continuationIndentCount,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (RefTypeSyntax result, bool changed) =
                node.ReformatStructure(options, continuationIndentCount, newLine, cancellationToken);

            bool startsHost = indentationWalker.StartsHost(node);
            SyntaxToken lastKeyword = result.GetLastKeyword();
            SyntaxToken typeStart = result.Type.GetFirstToken();

            if (lastKeyword.Span.ConnectsOnTheSameLineWith(typeStart.Span, result.SyntaxTree, cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, typeStart, options)
                && !(startsHost && typeStart.FollowsNarrowLeftPart(options, cancellationToken))
            )
            {
                (result, _) =
                    result.ReformatBoundaries(
                        [result.GetLastKeyword(), result.Type],
                        BoundaryLayout.Structural(continuationIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed = true;
            }

            SyntaxToken readonlyKeyword = result.ReadOnlyKeyword;

            if (readonlyKeyword.RawKind != 0
                && result.RefKeyword.Span.ConnectsOnTheSameLineWith(
                    readonlyKeyword.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                && indentationWalker.IsMaxLineLengthExceeded(node, result, readonlyKeyword, options)
                && !(startsHost && readonlyKeyword.FollowsNarrowLeftPart(options, cancellationToken))
            )
            {
                (result, _) =
                    result.ReformatBoundaries(
                        [result.RefKeyword, result.ReadOnlyKeyword],
                        BoundaryLayout.Structural(continuationIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed = true;
            }

            return (result, changed);
        }

        /// <summary>
        /// Predicts whether this ref type's own underlying-type move leaves the host's current line fitting, so
        /// the host can keep the whole ref type in place. Measures the line through the last keyword at the
        /// supplied structural level; an already separated underlying type predicts no fit.
        /// No layout is generated, applied or requested.
        /// </summary>
        /// <example>With a method host at baseline 1 and max_line_length = 24, after the name moved:
        /// <code>
        ///     public ref readonly int
        ///         M();
        /// </code>
        /// Result: true; <c>    public ref readonly</c> is 23 columns.</example>
        internal bool FitsAfterUnderlyingTypeSplit(
            SyntaxNode context,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken lastKeyword = node.GetLastKeyword();

            return lastKeyword.Span.ConnectsOnTheSameLineWith(
                    node.Type.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                && !context.IsMaxLineLengthExceeded(options, lastKeyword, indentCount, lastKeyword, cancellationToken);
        }

        /// <summary>
        /// Normalizes only the ref/readonly and last-keyword/type boundaries at the continuation level, starting a
        /// line before a multiline underlying type. Other authored code-line separation and inline spacing stay.
        /// </summary>
        /// <example>With continuationIndentCount = 1:
        /// <code><![CDATA[
        /// // Before:
        /// delegate
        ///     ref readonly System.Collections.Generic.List<
        ///         int
        ///     >
        ///     D();
        /// // After (Changed = true; the type interior is unchanged):
        /// delegate
        ///     ref readonly
        ///     System.Collections.Generic.List<
        ///         int
        ///     >
        ///     D();
        /// ]]></code></example>
        private (RefTypeSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint continuationIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool hasReadonly = node.ReadOnlyKeyword.RawKind != 0;
            SyntaxToken lastKeyword = node.GetLastKeyword();
            BoundaryLayout layout = BoundaryLayout.Structural(continuationIndentCount, breakRequired: false);

            BoundaryLayout typeLayout =
                BoundaryLayout.Structural(
                    continuationIndentCount,
                    breakRequired: node.Type.Span.IsMultiline(node.SyntaxTree, cancellationToken)
                );

            (
                SyntaxTriviaList trailingTrivia,
                bool trailingChanged,
                SyntaxTriviaList leadingTrivia,
                bool leadingChanged
            ) =
                lastKeyword.ReformatBoundaryTrivia(node.Type, typeLayout, options, newLine, cancellationToken);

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

        /// <summary>Returns <c>readonly</c> when present, otherwise <c>ref</c>.</summary>
        private SyntaxToken GetLastKeyword() =>
            node.ReadOnlyKeyword.RawKind != 0
                ? node.ReadOnlyKeyword
                : node.RefKeyword;
    }
}

using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EventFieldDeclarationSyntaxExtensions
{
    extension(EventFieldDeclarationSyntax node)
    {
        /// <summary>
        /// Formats event-field-owned header, terminator and attribute boundaries, then applies header width
        /// reductions from right to left: the whole declaration start, the event keyword, then modifiers one by
        /// one, remeasuring after each move and stopping when the header lines fit. The first header component
        /// never moves. The containing type owns the first event-field start; attribute lists and variable
        /// declarations retain their interior formatting.
        /// </summary>
        /// <example>At event-field baseline 1 with max_line_length = 20:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static event D E;
        /// }
        /// // After ("public static" fits, so static stays):
        /// class C
        /// {
        ///     public static
        ///         event
        ///         D E;
        /// }
        /// // Before and after (unchanged: compact boundaries preserve inline spacing):
        /// class C
        /// {
        ///     [System.Obsolete] public   event System.Action E  ;
        /// }
        /// </code></example>
        internal (EventFieldDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (EventFieldDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            // Declarator chopping and initializer splits belong to their own owners; when they suffice, header moves wait.
            if (result.Declaration.FitsAfterDeclaratorSplits(result, options, indentCount, cancellationToken))
            {
                return (result, changed);
            }

            bool widthChanged = false;

            if (result.CanWrap(result.Declaration.GetFirstToken(), options, indentCount, cancellationToken))
            {
                (result, _) =
                    result.ReformatBreakBefore(
                        result.EventKeyword,
                        result.Declaration,
                        options,
                        indentCount,
                        newLine,
                        cancellationToken
                    );

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
                widthChanged = true;
            }

            if (result.Modifiers.Count > 0
                && result.CanWrap(result.EventKeyword, options, indentCount, cancellationToken)
            )
            {
                (result, _) =
                    result.ReformatBreakBefore(
                        result.Modifiers[result.Modifiers.Count - 1],
                        result.EventKeyword,
                        options,
                        indentCount,
                        newLine,
                        cancellationToken
                    );

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
                widthChanged = true;
            }

            for (int index = result.Modifiers.Count - 1; index > 0; index--)
            {
                if (!result.CanWrap(result.Modifiers[index], options, indentCount, cancellationToken))
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBreakBefore(
                        result.Modifiers[index - 1],
                        result.Modifiers[index],
                        options,
                        indentCount,
                        newLine,
                        cancellationToken
                    );

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
                widthChanged = true;
            }

            return (result, changed || widthChanged);
        }

        /// <summary>
        /// Formats modifier, event-keyword and whole-declaration start boundaries at one flat continuation level,
        /// standalone terminators at the event-field baseline, and exterior attribute-sequence placement.
        /// Preserves authored code-line separation and inline spacing.
        /// </summary>
        /// <example>At event-field baseline 1 with default options:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     [System.Obsolete] public
        ///
        /// event
        /// System.Action E
        ///         ;
        /// }
        /// // After:
        /// class C
        /// {
        ///     [System.Obsolete]
        ///     public
        ///         event
        ///         System.Action E
        ///     ;
        /// }
        /// </code></example>
        private (EventFieldDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (EventFieldDeclarationSyntax result, bool headerChanged) =
                node.ReformatBoundaries(
                    [.. node.Modifiers, node.EventKeyword, node.Declaration],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [result.Declaration, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            return (result, headerChanged || terminatorChanged || attributesChanged);
        }

        /// <summary>
        /// Returns the first modifier, or the event keyword without modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: [System.Obsolete] public event System.Action E;
        /// // Result: the public keyword token.
        /// // Input: event System.Action E;
        /// // Result: the event keyword token.
        /// </code>
        /// </example>
        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.EventKeyword;

        /// <summary>
        /// Tests only the line that moving this still-inline component can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// A component after code not wider than one indentation level stays, since moving it gains no width.
        /// </summary>
        /// <example>At event-field baseline 1 with max_line_length = 30:
        /// <code>
        /// // Input: public event System.Action Changed; first = System
        /// // Result: true; the 39-character line exceeds 30.
        /// // Input: event System.Action E; first = System
        /// // Result: false; the 26-character line fits.
        /// </code></example>
        private bool CanWrap(
            SyntaxToken first,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, first, cancellationToken)
                || first.FollowsNarrowLeftPart(options, cancellationToken)
            )
            {
                return false;
            }

            uint lineIndentCount =
                indentCount
                + (
                    node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                        ? 0u
                        : 1u
                );

            return node.IsMaxLineLengthExceeded(options, first, lineIndentCount, cancellationToken);
        }

        /// <summary>
        /// Breaks before <paramref name="next"/> at header-continuation indentation, preserving both
        /// components' interiors.
        /// </summary>
        /// <example>With previous = event, next = the declaration, and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        ///     public event System.Action E;
        /// // After (Changed = true):
        ///     public event
        ///         System.Action E;
        /// </code></example>
        private (EventFieldDeclarationSyntax Node, bool Changed) ReformatBreakBefore(
            SyntaxNodeOrToken previous,
            SyntaxNodeOrToken next,
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [previous, next],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
    }

    extension(EventFieldDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this event field declaration's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  public  static  event  System.Action E ;
        /// // After:
        /// [A][B(false)] public static event System.Action E;
        /// ]]></code></example>
        internal (EventFieldDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this event field declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.EventKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Declaration) => InlineSeparator.None,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when right.Is(node.EventKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

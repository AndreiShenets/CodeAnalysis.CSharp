using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FieldDeclarationSyntaxExtensions
{
    extension(FieldDeclarationSyntax node)
    {
        /// <summary>
        /// Formats field-owned header, terminator and attribute boundaries, then applies header width
        /// reductions from right to left: the whole declaration start, then modifiers one by one, remeasuring
        /// after each move and stopping when the header lines fit. The first modifier never moves.
        /// The containing type owns the first field start; attribute lists and variable declarations retain
        /// their interior formatting.
        /// </summary>
        /// <example>At field baseline 1 with max_line_length = 20:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static readonly int Value;
        /// }
        /// // After ("public static" fits, so static stays):
        /// class C
        /// {
        ///     public static
        ///         readonly
        ///         int Value;
        /// }
        /// // Before and after (unchanged: compact boundaries preserve inline spacing):
        /// class C
        /// {
        ///     [System.Obsolete] public   int Value  ;
        /// }
        /// </code></example>
        internal (FieldDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool declarationWillBeMultiline = node.Declaration.WillBeMultiline(options, indentationWalker, cancellationToken);

            (FieldDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, declarationWillBeMultiline, cancellationToken);

            // Declarator chopping and initializer splits belong to their own owners; when they suffice, header moves wait.
            if (result.Modifiers.Count == 0
                || result.Declaration.FitsAfterDeclaratorSplits(result, options, indentCount, cancellationToken)
            )
            {
                return (result, changed);
            }

            bool widthChanged = false;

            if (result.CanWrap(result.Declaration.GetFirstToken(), options, indentCount, cancellationToken))
            {
                (result, _) =
                    result.ReformatBreakBefore(
                        result.Modifiers.Last(),
                        result.Declaration,
                        options,
                        indentCount,
                        newLine,
                        cancellationToken
                    );

                (result, _) =
                    result.ReformatStructure(options, indentCount, newLine, declarationWillBeMultiline, cancellationToken);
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

                (result, _) =
                    result.ReformatStructure(options, indentCount, newLine, declarationWillBeMultiline, cancellationToken);
                widthChanged = true;
            }

            return (result, changed || widthChanged);
        }

        /// <summary>
        /// Formats modifier and whole-declaration start boundaries at one flat continuation level,
        /// standalone terminators at the field baseline, and exterior attribute-sequence placement.
        /// Preserves authored code-line separation and inline spacing. Attributes take their own line when a break
        /// remains between the field's parts or <paramref name="declarationWillBeMultiline"/>, predicted on the
        /// original field, so a break the declaration's owners join keeps them inline.
        /// </summary>
        /// <example>At field baseline 1 with default options:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     [System.Obsolete] public
        ///
        /// static
        /// int Value
        ///         ;
        /// }
        /// // After:
        /// class C
        /// {
        ///     [System.Obsolete]
        ///     public
        ///         static
        ///         int Value
        ///     ;
        /// }
        /// // Before and After (the type's rank break joins, declarationWillBeMultiline = false):
        /// class C
        /// {
        ///     [System.Obsolete] int
        ///         [] f = [];
        /// }
        /// </code></example>
        private (FieldDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            bool declarationWillBeMultiline,
            CancellationToken cancellationToken
        )
        {
            (FieldDeclarationSyntax result, bool headerChanged) =
                node.ReformatBoundaries(
                    [.. node.Modifiers, node.Declaration],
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
                result.ReformatAttributeSequence(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    declarationWillBeMultiline
                    || result.HasBreakBetweenDirectParts(
                        result.Modifiers.Count > 0
                            ? result.Modifiers[0]
                            : result.Declaration.GetFirstToken(),
                        result.SemicolonToken,
                        cancellationToken
                    )
                );

            return (result, headerChanged || terminatorChanged || attributesChanged);
        }

        /// <summary>
        /// Tests only the line that moving this still-inline component can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// A component after code not wider than one indentation level stays, since moving it gains no width.
        /// </summary>
        /// <example>At field baseline 1 with max_line_length = 30:
        /// <code>
        /// // Input: public static readonly int Value; first = int
        /// // Result: true; the 35-character line exceeds 30.
        /// // Input: public static readonly int V; first = int
        /// // Result: false; the 30-character line fits.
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
                    node.Modifiers[0].Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                        ? 0u
                        : 1u
                );

            return node.IsMaxLineLengthExceeded(options, first, lineIndentCount, cancellationToken);
        }

        /// <summary>
        /// Breaks before <paramref name="next"/> at header-continuation indentation, preserving both
        /// components' interiors.
        /// </summary>
        /// <example>With previous = static, next = the declaration, and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        ///     public static int Value;
        /// // After (Changed = true):
        ///     public static
        ///         int Value;
        /// </code></example>
        private (FieldDeclarationSyntax Node, bool Changed) ReformatBreakBefore(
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

    extension(FieldDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this field declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [Obsolete]  public  static  int First = 1 ;
        /// // After:
        /// [Obsolete] public static int First = 1;
        /// ]]></code></example>
        internal (FieldDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this field declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Declaration) => InlineSeparator.None,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.Is(node.Declaration) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}

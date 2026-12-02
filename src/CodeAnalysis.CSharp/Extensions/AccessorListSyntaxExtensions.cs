using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AccessorListSyntaxExtensions
{
    extension(AccessorListSyntax node)
    {
        /// <summary>
        /// Normalizes brace/direct-accessor boundaries before measuring a compact list's current opener line.
        /// Authored multiline shape, an opener starting its own line, and excess line width chop direct accessors
        /// at the list baseline +1, with the closer at baseline. Fitting inline spacing and authored
        /// inter-accessor grouping survive. Only the list's own opener placement is observed, never its host.
        /// The walker supplies current enclosing measurement context without registering the candidate.
        /// The host owns opener placement; accessor interiors are left to ordinary child traversal.
        /// </summary>
        /// <example>At baseline 1, with default indentation and max_line_length = 52:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int Initialized { get =&gt; 0; set =&gt; System.GC.KeepAlive(value); }
        /// }
        /// // After this operation alone (the host still owns moving the opener below its header):
        /// class C
        /// {
        ///     public int Initialized {
        ///         get =&gt; 0;
        ///         set =&gt; System.GC.KeepAlive(value);
        ///     }
        /// }
        /// </code>
        /// A fitting compact list such as <c>public int P { get; set; }</c> stays unchanged.
        /// </example>
        /// <example>At baseline 1, an opener starting its own line expands the list:
        /// <code>
        /// // Before:
        ///     public int P
        ///     { get; set; }
        /// // After:
        ///     public int P
        ///     {
        ///         get;
        ///         set;
        ///     }
        /// </code></example>
        internal (AccessorListSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Accessors.Count == 0)
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);

            // An opener on its own line already gives the list a block shape; a compact interior would hide it.
            // An accessor that will be multiline expands the list in the same pass, before accessors are visited;
            // a break inside an accessor that its owners will join does not.
            bool expanded =
                node.HasBreakBetweenDirectParts(cancellationToken)
                || indentationWalker.IsLeading(node.OpenBraceToken)
                || node.Accessors.Any(
                    accessor => accessor.WillBeMultiline(options, indentationWalker, cancellationToken)
                );

            (AccessorListSyntax result, bool normalized) =
                node.ReformatInterior(
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            bool widthChanged = false;

            // A compact list that spans lines has only breaks its accessors will join, so it measures as joined; a
            // declaration type whose only breaks its owners will join is measured joined on the opener's line.
            if (!expanded
                && (
                    indentationWalker.IsMaxLineLengthExceeded(node, result, options)
                    || (
                        node.Parent is BasePropertyDeclarationSyntax { Type: { } type } declaration
                        && type.WillJoinToOneLine(options, indentationWalker, cancellationToken)
                        && declaration.IsJoinedPartLineExceeded(
                            options,
                            node.OpenBraceToken,
                            type,
                            cancellationToken
                        ) == true
                    )
                    || (
                        result.HasMultilineSpan(cancellationToken)
                        && indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.OpenBraceToken,
                            result.CloseBraceToken,
                            options
                        )
                    )
                )
            )
            {
                (result, widthChanged) =
                    result.ReformatInterior(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Reports whether a compact nonempty list's current declaration-bounded opener line requires its own
        /// width expansion. Lets a host establish exterior placement before ordinary child traversal, without
        /// executing accessor formatting or generating expanded contents.
        /// </summary>
        /// <example>With max_line_length = 45:
        /// <code>
        /// // true:
        ///     public int this[int first, int second] { get =&gt; 0; }
        /// // false:
        ///     public int this[int i] { get =&gt; i; }
        /// </code></example>
        internal bool WillExpandForWidth(
            SyntaxNode context,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            node.Accessors.Count > 0
            && node.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
            && context.IsMaxLineLengthExceeded(options, node.OpenBraceToken, cancellationToken);

        /// <summary>
        /// Applies the selected compact or chopped shape to a nonempty list's owned interior boundaries.
        /// Removes brace-edge gaps while preserving authored inter-accessor blank lines, without adding any.
        /// Direct accessor starts use baseline +1, the closer uses baseline, and standalone closer comments
        /// use baseline +1. Accessor interiors, opener placement and exterior trivia remain unchanged.
        /// </summary>
        /// <example>At baseline 1 with expanded = true and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int P
        ///     { get;
        ///
        /// private set;
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     public int P
        ///     {
        ///         get;
        ///
        ///         private set;
        ///     }
        /// }
        /// </code>
        /// With expanded = false, an already-inline <c>{ get; private set; }</c> keeps its spacing.
        /// </example>
        private (AccessorListSyntax Node, bool Changed) ReformatInterior(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (AccessorListSyntax result, bool firstChanged) =
                node.ReformatBoundaries(
                    [node.OpenBraceToken, node.Accessors[0]],
                    expanded
                        ? BoundaryLayout.BlockStart(indentCount + 1)
                        : BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool accessorsChanged) =
                result.ReformatBoundaries(
                    result.Accessors,
                    BoundaryLayout.Grouped(indentCount + 1, breakRequired: expanded),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Accessors[result.Accessors.Count - 1], result.CloseBraceToken],
                    expanded
                        ? BoundaryLayout.BlockEnd(codeIndent: indentCount, commentIndent: indentCount + 1)
                        : BoundaryLayout.Structural(indentCount, breakRequired: false).WithCommentIndent(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, firstChanged || accessorsChanged || closerChanged);
        }
    }

    extension(AccessorListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this accessor list's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// {  get;  set;  }
        /// // After:
        /// { get; set; }
        /// ]]></code></example>
        internal (AccessorListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this accessor list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Accessors) => InlineSeparator.Space,
                _ => null
            };
    }
}

using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AccessorDeclarationSyntaxExtensions
{
    extension(AccessorDeclarationSyntax node)
    {
        /// <summary>
        /// Formats accessor-owned attribute, modifier/keyword, body-start and terminator boundaries.
        /// Moves an overlong compact block first, then header parts right to left, stopping when their lines fit.
        /// The first header token never moves. Arrow clauses retain their authored exterior placement;
        /// their own formatter decides expression breaks. Child interiors and the accessor's first-token
        /// placement remain with their owners.
        /// </summary>
        /// <example>At accessor level 2, default indentation and max_line_length = 26:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int P
        ///     {
        ///         get =&gt; 0;
        ///         protected internal set { }
        ///     }
        /// }
        /// // After (block, then keyword; the remaining modifier line fits exactly):
        /// class C
        /// {
        ///     public int P
        ///     {
        ///         get =&gt; 0;
        ///         protected internal
        ///             set
        ///         { }
        ///     }
        /// }
        /// </code></example>
        internal (AccessorDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (AccessorDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            (result, bool headerChanged) =
                result.ReformatHeaderPartsForWidth(
                    current => current.GetHeaderParts(),
                    current => current.ReformatStructure(options, indentCount, newLine, cancellationToken).Node,
                    indentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || headerChanged);
        }

        /// <summary>
        /// Predicts whether this accessor will be multiline after its own formatting: it has breaks between direct
        /// parts, a direct child will be multiline, or its attribute sequence will separate for width or the
        /// declaration syntax-width limit. Read-only.
        /// </summary>
        /// <example><code>
        /// [MethodImpl(MethodImplOptions.AggressiveInlining)] get => value; // true: exceeds 50-character attribute limit
        /// get { return 1; }                                                // true: block body will expand
        /// get;                                                             // false
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || (
                node.AttributeLists.Count > 0
                && (
                    node.IsAttributeLineLengthExceeded(node.AttributeLists[0], options, cancellationToken)
                    || node.IsSyntaxLineWidthExceeded(
                        node.AttributeLists[0].OpenBracketToken,
                        TypeDeclarationWidthExtensions.PlacementSyntaxWidthLimit,
                        options.IndentSize,
                        cancellationToken
                    )
                )
            );

        /// <summary>
        /// Normalizes header continuations and standalone semicolons before attribute and body placement.
        /// A multiline header/body or excess width separates the whole block at the accessor baseline;
        /// multiline attributes alone do not separate a compact body. An authored leading arrow uses
        /// baseline +1 without changing its interior. Attributes reconcile after actual owned moves.
        /// </summary>
        /// <example>At accessor level 2 with default options:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int P
        ///     {
        ///         [System.Obsolete] get {
        ///             return 0;
        ///         }
        ///     }
        /// }
        /// // After (block interior unchanged):
        /// class C
        /// {
        ///     public int P
        ///     {
        ///         [System.Obsolete]
        ///         get
        ///         {
        ///             return 0;
        ///         }
        ///     }
        /// }
        /// // Before and after (unchanged: fitting compact accessors):
        /// class C
        /// {
        ///     public int P { get; private set; }
        /// }
        /// </code></example>
        private (AccessorDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (AccessorDeclarationSyntax result, bool headerChanged) =
                node.ReformatBoundaries(
                    node.GetHeaderParts(),
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool terminatorChanged = false;

            if (result.Body is null && result.SemicolonToken.RawKind != 0)
            {
                (result, terminatorChanged) =
                    result.ReformatBoundaries(
                        [result.ExpressionBody?.AsSyntaxNodeOrToken() ?? result.Keyword, result.SemicolonToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            bool bodyChanged = false;

            if (result.Body is { } body)
            {
                SyntaxToken firstHeader =
                    result.Modifiers.Count > 0
                        ? result.Modifiers[0]
                        : result.Keyword;

                bool separate =
                    TextSpan.FromBounds(firstHeader.SpanStart, result.Span.End)
                        .IsMultiline(result.SyntaxTree, cancellationToken)
                    || result.IsMaxLineLengthExceeded(options, body.GetFirstToken(), cancellationToken);

                (result, bodyChanged) =
                    result.ReformatBoundaries(
                        [result.Keyword, body],
                        BoundaryLayout.Structural(indentCount, separate),
                        options,
                        newLine,
                        cancellationToken
                    );
            }
            else if (result.ExpressionBody is { } expressionBody)
            {
                (result, bodyChanged) =
                    result.ReformatBoundaries(
                        [result.Keyword, expressionBody],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool attributesReconciled) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            return (
                result,
                headerChanged
                    || terminatorChanged
                    || attributesChanged
                    || bodyChanged
                    || attributesReconciled
            );
        }

        /// <summary>Returns only direct header tokens in source order, excluding attributes and body/terminator.</summary>
        /// <example><c>protected internal set { }</c> returns protected, internal, set; <c>get;</c> returns get.</example>
        private List<SyntaxNodeOrToken> GetHeaderParts() =>
            [.. node.Modifiers, node.Keyword];
    }

    extension(AccessorDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this accessor declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// protected  internal  set ;
        /// // After:
        /// protected internal set;
        /// ]]></code></example>
        internal (AccessorDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this accessor declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.Is(node.Keyword) => InlineSeparator.Space,
                _ when right.Is(node.Body) => InlineSeparator.Space,
                _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                _ => null
            };
    }
}

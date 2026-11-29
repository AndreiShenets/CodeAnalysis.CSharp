using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DestructorDeclarationSyntaxExtensions
{
    extension(DestructorDeclarationSyntax node)
    {
        /// <summary>
        /// Formats destructor-owned header, body-start, attribute and semicolon boundaries.
        /// Applies required placement before exterior attribute width, whole-body movement and the
        /// <c>~Name()</c> fallback below modifiers, then the second modifier. Child interiors remain unchanged and
        /// retain their own formatters.
        /// </summary>
        /// <example>At declaration baseline 1 with default options:
        /// <code>
        /// // Before:
        ///     unsafe
        /// ~
        ///     C() { }
        /// // After:
        ///     unsafe
        ///         ~C()
        ///     { }
        /// </code></example>
        internal (DestructorDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (DestructorDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            (result, bool bodyChanged) =
                result.ReformatBodyPlacement(options, indentCount, newLine, cancellationToken, forWidth: true);

            bool structureChanged = false;

            if (bodyChanged)
            {
                (result, structureChanged) =
                    result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            (result, bool nameChanged) =
                result.ReformatNamePlacement(options, indentCount, newLine, cancellationToken);

            bool reconciled = false;

            if (nameChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            (result, bool modifiersChanged) =
                result.ReformatModifiersForWidth(options, indentCount, newLine, cancellationToken);

            return (result, changed || bodyChanged || structureChanged || nameChanged || reconciled || modifiersChanged);
        }

        /// <summary>
        /// Moves modifiers after the first to the header continuation, right to left, once <c>~Name()</c> no longer
        /// shares the modifier line. Each modifier moves only while its current line is still overlong.
        /// Reconciles owned placement after each move; the first modifier keeps the declaration's first line.
        /// </summary>
        /// <example>At declaration baseline 1 with max_line_length = 16:
        /// <code>
        /// // Before:
        ///     unsafe extern
        ///         ~C();
        /// // After:
        ///     unsafe
        ///         extern
        ///         ~C();
        /// </code></example>
        private (DestructorDeclarationSyntax Node, bool Changed) ReformatModifiersForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            DestructorDeclarationSyntax result = node;
            bool changed = false;

            bool nameSeparated =
                result.Modifiers.Count > 1
                && !result.Modifiers[result.Modifiers.Count - 1]
                    .Span
                    .ConnectsOnTheSameLineWith(result.TildeToken.Span, result.SyntaxTree, cancellationToken);

            for (int index = result.Modifiers.Count - 1; nameSeparated && index > 0; index--)
            {
                SyntaxToken modifier = result.Modifiers[index];

                if (!result.Modifiers[index - 1].Span.ConnectsOnTheSameLineWith(modifier.Span, result.SyntaxTree, cancellationToken)
                    || !result.IsMaxLineLengthExceeded(options, modifier, cancellationToken)
                    || modifier.FollowsNarrowLeftPart(options, cancellationToken)
                )
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [result.Modifiers[index - 1], modifier],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
                changed = true;
            }

            return (result, changed);
        }

        /// <summary>Returns the destructor-owned header start, excluding attributes and exterior trivia.</summary>
        /// <example><c>[System.Obsolete] unsafe ~C() { }</c> returns unsafe; <c>~C() { }</c> returns ~.</example>
        private SyntaxToken GetFirstHeaderToken() => node.Modifiers.Count > 0 ? node.Modifiers[0] : node.TildeToken;

        /// <summary>
        /// Joins whitespace-only tilde/name and name/parameter-opener boundaries, then establishes owned
        /// continuations, body start and terminator before applying the shared exterior attribute operation.
        /// The containing declaration owns the destructor's first start; all child interiors remain opaque.
        /// </summary>
        /// <example>At declaration baseline 1:
        /// <code>
        /// // Before:
        ///     [System.Obsolete] unsafe
        /// ~C() { }
        /// // After:
        ///     [System.Obsolete]
        ///     unsafe
        ///         ~C()
        ///     { }
        /// // Before and After (unchanged: the comment protects the name):
        ///     ~ /* name */
        ///         C()
        ///     { }
        /// </code></example>
        private (DestructorDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (DestructorDeclarationSyntax result, bool joined) =
                node.JoinAttachmentBoundaries(cancellationToken);

            (result, bool headerChanged) =
                result.ReformatBoundaries(
                    [.. result.Modifiers, result.TildeToken, result.Identifier, result.ParameterList],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool bodyChanged) =
                result.ReformatBodyPlacement(options, indentCount, newLine, cancellationToken);

            bool semicolonChanged = false;

            if (result.SemicolonToken.RawKind != 0)
            {
                (result, semicolonChanged) =
                    result.ReformatBoundaries(
                        [result.ExpressionBody ?? (SyntaxNodeOrToken)result.ParameterList, result.SemicolonToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    result.AttributeLists.Count > 0
                        ? TextSpan.FromBounds(result.GetFirstHeaderToken().SpanStart, result.Span.End)
                            .IsMultilineAfterEmptyJoin(result.ParameterList, result.SyntaxTree, cancellationToken)
                        : null
                );

            return (result, joined || headerChanged || bodyChanged || semicolonChanged || attributesChanged);
        }

        /// <summary>
        /// Joins the tilde to the name and the name to the parameter opener with no separator when only
        /// whitespace separates them. Non-whitespace trivia protects separation; the list interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        ///     ~
        ///         C
        ///         () { }
        /// // After:
        ///     ~C() { }
        /// // Before and After (unchanged: comments protect both boundaries):
        ///     ~ /* name */
        ///         C // parameters
        ///         () { }
        /// </code></example>
        private (DestructorDeclarationSyntax Node, bool Changed) JoinAttachmentBoundaries(
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList tildeTrailing, SyntaxTriviaList nameLeading, bool nameJoined) =
                node.TildeToken.JoinWhitespaceOnlyBoundary(node.Identifier, default, cancellationToken);

            (SyntaxTriviaList nameTrailing, SyntaxTriviaList openerLeading, bool openerJoined) =
                node.Identifier.JoinWhitespaceOnlyBoundary(node.ParameterList, default, cancellationToken);

            if (!nameJoined && !openerJoined)
            {
                return (node, false);
            }

            SyntaxToken identifier = node.Identifier;

            if (nameJoined)
            {
                identifier = identifier.WithLeadingTrivia(nameLeading);
            }

            if (openerJoined)
            {
                identifier = identifier.WithTrailingTrivia(nameTrailing);
            }

            DestructorDeclarationSyntax result =
                node.WithTildeToken(nameJoined ? node.TildeToken.WithTrailingTrivia(tildeTrailing) : node.TildeToken)
                    .WithIdentifier(identifier)
                    .WithParameterList(
                        openerJoined
                            ? node.ParameterList.WithLeadingTrivia(openerLeading)
                            : node.ParameterList
                    );

            return (result, true);
        }

        /// <summary>
        /// Places a whole block below a multiline declaration, or as the selected width reduction.
        /// Places a whole arrow clause at the continuation after a boundary comment, or moves a compact clause
        /// intact as the selected width reduction. Does not split the arrow/expression boundary or reformat
        /// block braces/statements.
        /// </summary>
        /// <example>At declaration baseline 1 with max_line_length = 22:
        /// <code>
        /// // Before:
        ///     unsafe ~C() =&gt; _ = 0;
        /// // After (forWidth):
        ///     unsafe ~C()
        ///         =&gt; _ = 0;
        /// </code></example>
        private (DestructorDeclarationSyntax Node, bool Changed) ReformatBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool forWidth = false
        )
        {
            ParameterListSyntax header = node.ParameterList;

            if (node.Body is { } body)
            {
                bool required =
                    node.HasMultilineHeaderOrBody(cancellationToken)
                    || (forWidth && node.IsMaxLineLengthExceeded(options, body.GetFirstToken(), cancellationToken));

                return node.ReformatBoundaries(
                    [(SyntaxNodeOrToken)header, body],
                    BoundaryLayout.Structural(indentCount, required),
                    options,
                    newLine,
                    cancellationToken
                );
            }

            if (node.ExpressionBody is { } clause)
            {
                bool leading =
                    clause.IsLeading(cancellationToken)
                    || (clause.HasLeadingTrivia
                        && clause.GetLeadingTrivia().Span.IsMultiline(node.SyntaxTree, cancellationToken))
                    || (header.HasTrailingTrivia
                        && header.GetTrailingTrivia().Span.IsMultiline(node.SyntaxTree, cancellationToken))
                    || (
                        forWidth
                        && clause.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
                        && node.IsMaxLineLengthExceeded(options, clause.GetFirstToken(), cancellationToken)
                    );

                return node.ReformatBoundaries(
                    [(SyntaxNodeOrToken)header, clause],
                    BoundaryLayout.Structural(indentCount + 1, leading),
                    options,
                    newLine,
                    cancellationToken
                );
            }

            return (node, false);
        }

        /// <summary>
        /// Classifies the header and body span from the first header token, treating a parameter list as it will
        /// be after its own whitespace-only empty-interior join. Protected or nonempty multiline lists still count.
        /// </summary>
        /// <example>
        /// <code>
        /// // false: the list joins to ~C()
        ///     ~C(
        ///
        ///         ) { }
        /// // true: the modifier break is owned by the destructor
        ///     unsafe
        ///         ~C() { }
        /// </code></example>
        private bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            ParameterListSyntax list = node.ParameterList;
            SyntaxTree tree = node.SyntaxTree;
            int start = node.GetFirstHeaderToken().SpanStart;

            return list.IsSingleLineAfterEmptyJoin(cancellationToken)
                ? TextSpan.FromBounds(start, list.SpanStart).IsMultiline(tree, cancellationToken)
                    || TextSpan.FromBounds(list.Span.End, node.Span.End).IsMultiline(tree, cancellationToken)
                : TextSpan.FromBounds(start, node.Span.End).IsMultiline(tree, cancellationToken);
        }

        /// <summary>
        /// Moves an inline <c>~Name()</c> unit below its modifiers when its current line is still overlong.
        /// Preserves tilde/name/list attachment and the terminator; empty modifiers and separated names are unchanged.
        /// </summary>
        /// <example>At declaration baseline 1 with max_line_length = 22:
        /// <code>
        /// // Before:
        ///     extern ~LongName();
        /// // After:
        ///     extern
        ///         ~LongName();
        /// </code></example>
        private (DestructorDeclarationSyntax Node, bool Changed) ReformatNamePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Modifiers.Count == 0)
            {
                return (node, false);
            }

            SyntaxToken preceding = node.Modifiers[node.Modifiers.Count - 1];

            if (!preceding.Span.ConnectsOnTheSameLineWith(node.TildeToken.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, node.TildeToken, cancellationToken)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [preceding, node.TildeToken],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(DestructorDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this destructor declaration's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  extern  ~ C () ;
        /// // After:
        /// [A][B(false)] extern ~C();
        /// ]]></code></example>
        internal (DestructorDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this destructor declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.TildeToken) => InlineSeparator.None,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when right.Is(node.Body) => InlineSeparator.Space,
                _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.Is(node.TildeToken) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ => null
            };
    }
}

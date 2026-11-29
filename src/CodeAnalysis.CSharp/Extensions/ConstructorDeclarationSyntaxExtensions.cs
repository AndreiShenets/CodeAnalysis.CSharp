using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConstructorDeclarationSyntaxExtensions
{
    extension(ConstructorDeclarationSyntax node)
    {
        /// <summary>
        /// Formats constructor-owned header, initializer-start, body-start, attribute and semicolon boundaries.
        /// Applies required placement before exterior attribute width, whole-body or compact arrow-clause movement, initializer movement
        /// the identifier fallback and modifiers after the first, right to left. Child interiors remain unchanged
        /// and retain their own formatters.
        /// </summary>
        /// <example>At declaration baseline 1 with default options:
        /// <code>
        /// // Before:
        ///     public
        /// C() : base() { }
        /// // After:
        ///     public
        ///         C()
        ///         : base()
        ///     { }
        /// </code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            HeaderPrediction prediction =
                node.PredictHeader(node.GetFirstHeaderToken(), options, indentationWalker, cancellationToken);
            // A break inside the initializer's arguments that their owners will join keeps the initializer inline.
            bool initializerStaysMultiline =
                node.Initializer?.StaysMultiline(
                    new FormattingOptions(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding),
                    indentationWalker,
                    cancellationToken
                ) == true;

            (ConstructorDeclarationSyntax result, bool changed) =
                node.ReformatStructure(
                    options,
                    indentCount,
                    prediction,
                    initializerStaysMultiline,
                    newLine,
                    cancellationToken
                );

            (result, bool bodyChanged) =
                result.ReformatBodyPlacement(options, indentCount, prediction, newLine, cancellationToken, forWidth: true);

            bool initializerChanged = false;

            if (result.Initializer is { } initializer
                && !result.HasSeparatedInitializer(cancellationToken)
                && result.IsMaxLineLengthExceeded(options, initializer.GetFirstToken(), cancellationToken)
            )
            {
                (result, initializerChanged) =
                    result.ReformatInitializerPlacement(
                        options,
                        indentCount,
                        prediction,
                        initializerStaysMultiline,
                        newLine,
                        cancellationToken,
                        forWidth: true
                    );
            }

            bool structureChanged = false;

            if (bodyChanged || initializerChanged)
            {
                (result, structureChanged) =
                    result.ReformatStructure(
                        options,
                        indentCount,
                        prediction,
                        initializerStaysMultiline,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool nameChanged) =
                result.ReformatNamePlacement(options, indentCount, newLine, cancellationToken);

            bool reconciled = false;

            if (nameChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(
                        options,
                        indentCount,
                        prediction,
                        initializerStaysMultiline,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool modifiersChanged) =
                result.ReformatModifiersForWidth(
                    options,
                    indentCount,
                    prediction,
                    initializerStaysMultiline,
                    newLine,
                    cancellationToken
                );

            return (
                result,
                changed
                    || bodyChanged
                    || initializerChanged
                    || structureChanged
                    || nameChanged
                    || reconciled
                    || modifiersChanged
            );
        }

        /// <summary>
        /// Moves modifiers after the first to the header continuation, right to left, once the name no longer
        /// shares the modifier line. Each modifier moves only while its current line is still overlong.
        /// Reconciles owned placement after each move; the first modifier keeps the declaration's first line.
        /// </summary>
        /// <example>At declaration baseline 1 with max_line_length = 16:
        /// <code>
        /// // Before:
        ///     protected internal extern
        ///         C();
        /// // After:
        ///     protected
        ///         internal
        ///         extern
        ///         C();
        /// </code></example>
        private (ConstructorDeclarationSyntax Node, bool Changed) ReformatModifiersForWidth(
            FormattingOptions options,
            uint indentCount,
            HeaderPrediction prediction,
            bool initializerStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ConstructorDeclarationSyntax result = node;
            bool changed = false;

            bool nameSeparated =
                result.Modifiers.Count > 1
                && !result.Modifiers[result.Modifiers.Count - 1]
                    .Span
                    .ConnectsOnTheSameLineWith(result.Identifier.Span, result.SyntaxTree, cancellationToken);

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

                (result, _) =
                    result.ReformatStructure(
                        options,
                        indentCount,
                        prediction,
                        initializerStaysMultiline,
                        newLine,
                        cancellationToken
                    );
                changed = true;
            }

            return (result, changed);
        }

        /// <summary>Returns the constructor-owned header start, excluding attributes and exterior trivia.</summary>
        /// <example><c>[System.Obsolete] public C() { }</c> returns public; <c>C() { }</c> returns C.</example>
        internal SyntaxToken GetFirstHeaderToken() => node.Modifiers.Count > 0 ? node.Modifiers[0] : node.Identifier;

        /// <summary>Returns the immediate child whose exterior boundary precedes the body or semicolon.</summary>
        /// <example><c>C() : base() { }</c> returns the initializer; <c>C() { }</c> returns the parameter list.</example>
        private SyntaxNode GetLastHeaderPart() => (SyntaxNode?)node.Initializer ?? node.ParameterList;

        /// <summary>
        /// Establishes owned continuations and child starts before applying the shared exterior attribute operation.
        /// The containing declaration owns the constructor's first start; all child interiors remain opaque.
        /// </summary>
        /// <example>At declaration baseline 1:
        /// <code>
        /// // Before:
        ///     [System.Obsolete] public
        /// C() { }
        /// // After:
        ///     [System.Obsolete]
        ///     public
        ///         C()
        ///     { }
        /// </code></example>
        private (ConstructorDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            HeaderPrediction prediction,
            bool initializerStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ConstructorDeclarationSyntax result, bool openerJoined) =
                node.JoinParameterOpener(cancellationToken);

            (result, bool headerChanged) =
                result.ReformatBoundaries(
                    [.. result.Modifiers, result.Identifier, result.ParameterList],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool initializerChanged) =
                result.ReformatInitializerPlacement(
                    options,
                    indentCount,
                    prediction,
                    initializerStaysMultiline,
                    newLine,
                    cancellationToken
                );

            (result, bool bodyChanged) =
                result.ReformatBodyPlacement(options, indentCount, prediction, newLine, cancellationToken);

            bool semicolonChanged = false;

            if (result.SemicolonToken.RawKind != 0)
            {
                (result, semicolonChanged) =
                    result.ReformatBoundaries(
                        [result.ExpressionBody ?? result.GetLastHeaderPart(), result.SemicolonToken],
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
                        ? prediction.HeaderPartStaysMultiline
                            || result.HasBreakBetweenDirectParts(
                                result.GetFirstHeaderToken(),
                                result.GetLastToken(),
                                cancellationToken
                            )
                        : null
                );

            return (
                result,
                openerJoined
                    || headerChanged
                    || initializerChanged
                    || bodyChanged
                    || semicolonChanged
                    || attributesChanged
            );
        }

        /// <summary>
        /// Joins the parameter opener to the name with no separator when only whitespace separates them.
        /// Non-whitespace trivia protects separation; the list interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        ///     public C
        ///
        ///     (int value) { }
        /// // After:
        ///     public C(int value) { }
        /// // Before and After (unchanged: the comment protects the opener):
        ///     public C // parameters
        ///         (int value) { }
        /// </code></example>
        private (ConstructorDeclarationSyntax Node, bool Changed) JoinParameterOpener(
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.Identifier.JoinWhitespaceOnlyBoundary(node.ParameterList, default, cancellationToken);

            if (!joined)
            {
                return (node, false);
            }

            ConstructorDeclarationSyntax result =
                node.WithIdentifier(node.Identifier.WithTrailingTrivia(trailing))
                    .WithParameterList(node.ParameterList.WithLeadingTrivia(leading));

            return (result, true);
        }

        /// <summary>
        /// Places the whole initializer at the flat declaration continuation after a multiline signature/initializer
        /// or the caller's selected width step. An authored trailing colon retains its attachment to the signature.
        /// The signature and initializer count as multiline from predictions read on the original constructor
        /// (<paramref name="prediction"/>, <paramref name="initializerStaysMultiline"/>) or a break between the
        /// header's own parts, so a break inside an argument that its owner joins keeps the initializer inline.
        /// </summary>
        /// <example>At declaration baseline 1:
        /// <code>
        /// // Before:
        ///     public
        ///         C() : base() { }
        /// // After (initializer placement only):
        ///     public
        ///         C()
        ///         : base() { }
        /// // Before and After (unchanged: authored trailing colon):
        ///     C() :
        ///         base() { }
        /// </code></example>
        private (ConstructorDeclarationSyntax Node, bool Changed) ReformatInitializerPlacement(
            FormattingOptions options,
            uint indentCount,
            HeaderPrediction prediction,
            bool initializerStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool forWidth = false
        )
        {
            if (node.Initializer is not { } initializer)
            {
                return (node, false);
            }

            bool required =
                !node.HasTrailingInitializerColon(cancellationToken)
                && (
                    forWidth
                    || prediction.SignatureStaysMultiline
                    || node.HasBreakBetweenDirectParts(
                        node.GetFirstHeaderToken(),
                        node.ParameterList.GetLastToken(),
                        cancellationToken
                    )
                    || initializerStaysMultiline
                );

            return node.ReformatBoundaries(
                [(SyntaxNodeOrToken)node.ParameterList, initializer],
                BoundaryLayout.Structural(indentCount + 1, required),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>Identifies an initializer whose first token is attached to the signature but ends its source line.</summary>
        /// <example><c>C() : base() { }</c> returns false; the following returns true:
        /// <code>
        /// C() :
        ///     base() { }
        /// </code></example>
        private bool HasTrailingInitializerColon(CancellationToken cancellationToken) =>
            node.Initializer is { } initializer
            && node.ParameterList.Span.ConnectsOnTheSameLineWith(initializer.Span, node.SyntaxTree, cancellationToken)
            && initializer.GetFirstToken().TrailingTrivia.Span.IsMultiline(node.SyntaxTree, cancellationToken);

        /// <summary>Identifies a leading initializer or an authored trailing colon with its following code below the signature.</summary>
        /// <example><c>C() : base() { }</c> returns false; both of these return true:
        /// <code>
        /// C()
        ///     : base() { }
        /// C() :
        ///     base() { }
        /// </code></example>
        private bool HasSeparatedInitializer(CancellationToken cancellationToken) =>
            node.Initializer is { } initializer
            && (
                !node.ParameterList.Span.ConnectsOnTheSameLineWith(initializer.Span, node.SyntaxTree, cancellationToken)
                || node.HasTrailingInitializerColon(cancellationToken)
            );

        /// <summary>
        /// Places a whole block below a multiline declaration, or as the selected width reduction. The declaration
        /// counts as multiline when a part stays multiline (<paramref name="prediction"/>, read on the original
        /// constructor) or a break separates its own parts.
        /// Places a whole arrow clause after a separated initializer or boundary comment, or moves a compact clause
        /// intact as the selected width reduction, retaining its interior.
        /// Does not split a trailing arrow/expression boundary or reformat block braces/statements.
        /// </summary>
        /// <example>At declaration baseline 1:
        /// <code>
        /// // Before:
        ///     C()
        ///         : base() =&gt; System.GC.KeepAlive(this);
        /// // After:
        ///     C()
        ///         : base()
        ///         =&gt; System.GC.KeepAlive(this);
        /// </code></example>
        private (ConstructorDeclarationSyntax Node, bool Changed) ReformatBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            HeaderPrediction prediction,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool forWidth = false
        )
        {
            SyntaxNode header = node.GetLastHeaderPart();

            if (node.Body is { } body)
            {
                bool required =
                    prediction.HeaderPartStaysMultiline
                    || node.HasBreakBetweenDirectParts(node.GetFirstHeaderToken(), body.GetLastToken(), cancellationToken)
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
                    || node.HasSeparatedInitializer(cancellationToken)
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
        /// Moves an inline identifier below its modifiers when its current line is still overlong.
        /// Preserves parameter attachment and interiors; empty modifiers and already-separated names are unchanged.
        /// A compact nonempty parameter list whose retained prefix through '(' fits leaves the name for the list's
        /// own chopping, e.g. <c>public extern Cc(int first, int second);</c> at max_line_length = 30 is unchanged.
        /// </summary>
        /// <example>At declaration baseline 1 with max_line_length = 30:
        /// <code>
        /// // Before:
        ///     public extern LongConstructorName();
        /// // After:
        ///     public extern
        ///         LongConstructorName();
        /// </code></example>
        private (ConstructorDeclarationSyntax Node, bool Changed) ReformatNamePlacement(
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

            uint headerIndentCount =
                node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                    preceding.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            if (!preceding.Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, node.Identifier, cancellationToken)
                || node.Identifier.FollowsNarrowLeftPart(options, cancellationToken)
                || node.ParameterList.FitsAfterParameterChopping(
                    node,
                    node.Identifier,
                    options,
                    headerIndentCount,
                    cancellationToken
                )
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [preceding, node.Identifier],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(ConstructorDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this constructor declaration's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  protected  internal  C ()  : this(0)  { }
        /// // After:
        /// [A][B(false)] protected internal C() : this(0) { }
        /// ]]></code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this constructor declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when left.Is(node.Initializer) => InlineSeparator.Space,
                _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
                _ when right.Is(node.Initializer) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.Is(node.Body) => InlineSeparator.Space,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.Is(node.Identifier) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}

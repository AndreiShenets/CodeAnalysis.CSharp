using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class IndexerDeclarationSyntaxExtensions
{
    extension(IndexerDeclarationSyntax node)
    {
        /// <summary>
        /// Formats indexer-owned header, bracket-list attachment, attribute, accessor-list start, arrow start and
        /// terminator boundaries. Applies attribute/arrow reductions and places a compact accessor list that will
        /// expand before measuring earlier header parts. A fitting prefix through '[' leaves header placement to
        /// the bracket list's independent chopping. Otherwise moves the name with its attached list, the type and
        /// finally modifiers from right to left, remeasuring after each step. A fitting compact accessor list
        /// sharing the header prevents unnecessary header moves.
        /// Child interiors remain opaque; their formatters run only through ordinary rewriter traversal.
        /// </summary>
        /// <example>At declaration level 1, with max_line_length = 30 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public virtual decimal this[int i]
        ///     {
        ///         get =&gt; 0;
        ///     }
        /// }
        /// // After (both lines fit; the attached list remains compact):
        /// class C
        /// {
        ///     public virtual decimal
        ///         this[int i]
        ///     {
        ///         get =&gt; 0;
        ///     }
        /// }
        /// </code></example>
        internal (IndexerDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
            // keeps the header together, and width reductions stay with the header's own steps.
            FormattingOptions unbounded =
                new(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding);
            bool typeStaysMultiline = node.Type.StaysMultiline(unbounded, indentationWalker, cancellationToken);
            HeaderPrediction prediction =
                new(
                    node.WillBeMultilineByDirectParts(
                        node.GetFirstHeaderToken(),
                        node.GetLastToken(),
                        unbounded,
                        indentationWalker,
                        cancellationToken
                    ),
                    typeStaysMultiline
                    || node.ParameterList.StaysMultiline(unbounded, indentationWalker, cancellationToken)
                );
            uint parameterListIndentCount = indentationWalker.GetIndentCount(node.ParameterList);

            (IndexerDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, typeStaysMultiline, prediction, parameterListIndentCount, newLine, cancellationToken);

            // A compact list's own width expansion belongs to the accessor-list owner; header breaks
            // would only move the intact list below the header.
            if (result.HasCompactAccessorListOnHeaderLine(cancellationToken))
            {
                return (result, changed);
            }

            if (result.ParameterList.FitsAfterParameterChopping(
                    result,
                    result.GetFirstHeaderToken(),
                    options,
                    indentCount,
                    cancellationToken
                )
            )
            {
                return (result, changed);
            }

            bool nameChanged = false;

            if (result.CanWrap(result.GetNameToken(), options, indentCount, cancellationToken))
            {
                (result, nameChanged) =
                    result.ReformatNamePlacement(options, indentCount, newLine, cancellationToken);

                // The parameter list now continues the moved name's line, one level in.
                if (nameChanged)
                {
                    parameterListIndentCount = indentCount + 1;
                }

                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, prediction, parameterListIndentCount, newLine, cancellationToken);
            }

            bool typeChanged = false;

            if (result.Modifiers.Count > 0
                && result.CanWrap(result.Type.GetFirstToken(), options, indentCount, cancellationToken)
            )
            {
                (result, typeChanged) =
                    result.ReformatTypePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, prediction, parameterListIndentCount, newLine, cancellationToken);
            }

            bool modifiersChanged = false;

            // Modifiers wrap only once the type no longer shares the first header line.
            bool typeSeparated =
                result.Modifiers.Count > 0
                && !result.Modifiers[result.Modifiers.Count - 1]
                    .Span
                    .ConnectsOnTheSameLineWith(result.Type.GetFirstToken().Span, result.SyntaxTree, cancellationToken);

            for (int index = result.Modifiers.Count - 1; typeSeparated && index > 0; index--)
            {
                if (!result.CanWrap(result.Modifiers[index], options, indentCount, cancellationToken))
                {
                    continue;
                }

                (result, _) =
                    result.ReformatModifierPlacement(index, options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, prediction, parameterListIndentCount, newLine, cancellationToken);
                modifiersChanged = true;
            }

            return (result, changed || nameChanged || typeChanged || modifiersChanged);
        }

        /// <summary>
        /// Establishes owned starts and the terminator before measuring header width, preserving child interiors.
        /// A multiline header, including a multiline bracket list, or a multiline accessor list places the whole
        /// accessor list at the indexer baseline; the accessor owner's read-only width predicate also establishes
        /// that exterior placement before independent expansion. A fitting single-line list stays inline.
        /// An arrow clause whose expression starts on the arrow's line moves intact to the continuation level when
        /// its starting line exceeds the limit. Attributes reconcile after actual placement makes the declaration multiline.
        /// The accessor list moves below and a compact arrow continues the bracket list's line only when
        /// <paramref name="prediction"/>, read on the original indexer, or a break between its own parts says the
        /// header stays multiline, so a break a part's owner joins keeps the header together.
        /// </summary>
        /// <example>At declaration level 1 with max_line_length = 27:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int this[int i] =&gt; i;
        /// }
        /// // After:
        /// class C
        /// {
        ///     public int this[int i]
        ///         =&gt; i;
        /// }
        /// </code></example>
        private (IndexerDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
            HeaderPrediction prediction,
            uint parameterListIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (IndexerDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, typeStaysMultiline, newLine, cancellationToken);

            (result, bool terminatorChanged) =
                result.ReformatSemicolonBoundary(options, indentCount, newLine, cancellationToken);

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            bool bodyChanged = false;

            if (result.AccessorList is { } accessorList)
            {
                (result, bodyChanged) =
                    result.ReformatChildStart(
                        accessorList,
                        indentCount,
                        prediction.HeaderStaysMultiline
                            || result.HasBreakBetweenDirectParts(
                                result.GetFirstHeaderToken(),
                                accessorList.GetLastToken(),
                                cancellationToken
                            )
                            || accessorList.WillExpandForWidth(result, options, cancellationToken),
                        options,
                        newLine,
                        cancellationToken
                    );
            }
            else if (result.ExpressionBody is { } expressionBody)
            {
                // After a multiline signature, a compact clause continues the line where the bracket list starts.
                bool multilineSignature =
                    prediction.SignatureStaysMultiline && result.HasMultilineSignature(cancellationToken);

                (result, bodyChanged) =
                    result.ReformatChildStart(
                        expressionBody,
                        (multilineSignature ? parameterListIndentCount : indentCount) + 1,
                        (
                            multilineSignature
                            && expressionBody.Span.IsSingleLine(result.SyntaxTree, cancellationToken)
                        )
                        || result.IsJoinedArrowClauseOverWidth(expressionBody, options, cancellationToken),
                        options,
                        newLine,
                        cancellationToken
                    );

                // A parameter list whose line still exceeds once the arrow moves will chop as a child, so the arrow
                // already continues the line where the list starts.
                if (!multilineSignature
                    && result.ParameterList.Parameters.Count > 0
                    && result.ParameterList.OpenBracketToken.IsMaxLineLengthExceeded(options, cancellationToken)
                    && result.ExpressionBody is { } placed
                )
                {
                    (result, bool predictedChanged) =
                        result.ReformatChildStart(
                            placed,
                            parameterListIndentCount + 1,
                            placed.Span.IsSingleLine(result.SyntaxTree, cancellationToken),
                            options,
                            newLine,
                            cancellationToken
                        );

                    bodyChanged |= predictedChanged;
                }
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

        /// <summary>
        /// Returns the first modifier, or the first type token when there are no modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input indexer: [System.Obsolete] public int this[int i] =&gt; i;
        /// // Result: the public keyword token.
        /// // Input indexer: int this[int i] =&gt; i;
        /// // Result: the int keyword token.
        /// </code>
        /// </example>
        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.Type.GetFirstToken();

        /// <summary>
        /// Returns the first token of the name component: the explicit-interface specifier when present,
        /// otherwise the <c>this</c> keyword.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input indexer: int I.this[int i] =&gt; i;
        /// // Result: the I token of the specifier.
        /// // Input indexer: int this[int i] =&gt; i;
        /// // Result: the this keyword.
        /// </code>
        /// </example>
        private SyntaxToken GetNameToken() =>
            node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.ThisKeyword;

        /// <summary>
        /// Checks whether a single-line accessor list still shares the bracket-list closer's line.
        /// Observes only the list's exterior span, not its accessors.
        /// </summary>
        /// <example>
        /// <code>
        /// // true:
        ///     public int this[int i] { get =&gt; i; }
        /// // false (multiline list):
        ///     public int this[int i]
        ///     {
        ///         get =&gt; i;
        ///     }
        /// // false (no accessor list):
        ///     public int this[int i] =&gt; i;
        /// </code>
        /// </example>
        private bool HasCompactAccessorListOnHeaderLine(CancellationToken cancellationToken) =>
            node.AccessorList is { } accessorList
            && accessorList.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
            && node.ParameterList.CloseBracketToken.Span.ConnectsOnTheSameLineWith(
                accessorList.OpenBraceToken.Span,
                node.SyntaxTree,
                cancellationToken
            );

        /// <summary>
        /// Checks whether an arrow clause whose expression starts on the arrow's line begins on a line exceeding
        /// the limit within the indexer's measurement bounds. The expression may continue on later lines; an
        /// expression already separated from the arrow belongs to the clause's interior layout.
        /// </summary>
        /// <example>With max_line_length = 27 at declaration level 1:
        /// <code>
        /// // true (32 columns):
        ///     public int this[int i] =&gt; i;
        /// // false (separated expression):
        ///     public int this[int i] =&gt;
        ///         i;
        /// </code>
        /// </example>
        private bool IsJoinedArrowClauseOverWidth(
            ArrowExpressionClauseSyntax clause,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            clause.ArrowToken.Span.ConnectsOnTheSameLineWith(
                clause.Expression.GetFirstToken().Span,
                node.SyntaxTree,
                cancellationToken
            )
            && node.IsMaxLineLengthExceeded(options, clause.ArrowToken, cancellationToken);

        /// <summary>
        /// Tests only the line that moving this still-inline component can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// A component after code not wider than one indentation level stays, since moving it gains no width.
        /// </summary>
        /// <example>An overlong name line returns true; an over-indented otherwise fitting line returns false.</example>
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
        /// Normalizes direct header-component boundaries at one level beyond the indexer baseline and reattaches
        /// a whitespace-only <c>this</c>/bracket-list boundary. A comment-guarded bracket list stays separate at
        /// the header continuation. A separated <c>this</c> after an explicit-interface specifier uses one level
        /// beyond the specifier's starting line instead. Preserves component interiors, the specifier's terminal
        /// dot and inline spacing. A multiline ordinary type separates from modifiers and the name; RefType keeps
        /// its existing host-relative keyword layout rather than treating authored ref/readonly breaks as this trigger.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int this
        ///
        ///         [long i] =&gt; 0;
        ///     public int this // key
        ///               [string key] =&gt; 0;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     public int this[long i] =&gt; 0;
        ///     public int this // key
        ///         [string key] =&gt; 0;
        /// }
        /// </code>
        /// </example>
        /// <example>At declaration level 1, with a preformatted type interior:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     public System.Collections.Generic.List<
        ///             int
        ///         > this[int i] => null;
        /// }
        /// // After:
        /// class C
        /// {
        ///     public
        ///         System.Collections.Generic.List<
        ///             int
        ///         >
        ///         this[int i] => null;
        /// }
        /// ]]></code></example>
        private (IndexerDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool headerStartChanged = false;
            SyntaxToken firstHeader = node.GetFirstHeaderToken();

            if (node.AttributeLists.Count > 0 && firstHeader.IsLeading(cancellationToken))
            {
                // Declaration-leading trivia belongs to the attributes. Correct a separately
                // placed header token without altering attribute placement or exterior gaps.
                (SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                    firstHeader.ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

                if (leadingChanged)
                {
                    node = node.ReplaceToken(firstHeader, firstHeader.WithLeadingTrivia(leadingTrivia));
                    headerStartChanged = true;
                }
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.ThisKeyword.JoinWhitespaceOnlyBoundary(node.ParameterList, default, cancellationToken);

            if (joined)
            {
                SyntaxToken thisKeyword = node.ThisKeyword;
                SyntaxToken opener = node.ParameterList.OpenBracketToken;

                node =
                    node.ReplaceTokens(
                        [thisKeyword, opener],
                        (original, _) =>
                            original == thisKeyword
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

            List<SyntaxNodeOrToken> components =
                [
                    .. node.Modifiers,
                    node.Type,
                    node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.ThisKeyword
                ];

            (IndexerDeclarationSyntax newNode, bool changed) =
                node.ReformatBoundaries(
                    components,
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            node = newNode;

            if (node.Type is not RefTypeSyntax
                && typeStaysMultiline
            )
            {
                List<SyntaxNodeOrToken> typeComponents = [];

                if (node.Modifiers.Count > 0)
                {
                    typeComponents.Add(node.Modifiers.Last());
                }

                typeComponents.Add(node.Type);
                typeComponents.Add(node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.ThisKeyword);

                (newNode, bool typeChanged) =
                    node.ReformatBoundaries(
                        typeComponents,
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                node = newNode;
                changed |= typeChanged;
            }

            (newNode, bool openerChanged) =
                node.ReformatBoundaries(
                    [node.ThisKeyword, node.ParameterList],
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            node = newNode;
            changed |= headerStartChanged || joined || openerChanged;

            if (node.ExplicitInterfaceSpecifier is null)
            {
                return (node, changed);
            }

            // The specifier's starting line is the indexer line or an ordinary continuation line.
            uint specifierIndentCount =
                indentCount
                + (
                    node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                        node.ExplicitInterfaceSpecifier.GetFirstToken().Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                        ? 0u
                        : 1u
                );

            (newNode, bool thisChanged) =
                node.ReformatBoundaries(
                    [node.ExplicitInterfaceSpecifier, node.ThisKeyword],
                    BoundaryLayout.Structural(indentCount: specifierIndentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (newNode, changed || thisChanged);
        }

        /// <summary>
        /// Breaks before the name component at one level beyond the indexer baseline. An explicit-interface
        /// specifier and the attached bracket list move with <c>this</c>; their interiors remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int this[int i] { get =&gt; i; }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public int
        ///         this[int i] { get =&gt; i; }
        /// }
        /// </code>
        /// </example>
        private (IndexerDeclarationSyntax Node, bool Changed) ReformatNamePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Type, node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.ThisKeyword],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Breaks between the final modifier and the type at header-continuation indentation.
        /// Callers apply it only when a modifier precedes the type.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public virtual int this[int i] =&gt; i;
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public virtual
        ///         int this[int i] =&gt; i;
        /// }
        /// </code>
        /// </example>
        private (IndexerDeclarationSyntax Node, bool Changed) ReformatTypePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Modifiers.Last(), node.Type],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Breaks before the modifier at <paramref name="index"/> at header-continuation indentation.
        /// Callers select a modifier after the first one, from right to left, while the modifier line is overlong.
        /// </summary>
        /// <example>
        /// With <c>index = 1</c>, four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// abstract class C
        /// {
        ///     protected abstract
        ///         int this[int i] { get; }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// abstract class C
        /// {
        ///     protected
        ///         abstract
        ///         int this[int i] { get; }
        /// }
        /// </code>
        /// </example>
        private (IndexerDeclarationSyntax Node, bool Changed) ReformatModifierPlacement(
            int index,
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Modifiers[index - 1], node.Modifiers[index]],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Places an immediate accessor-list or arrow-clause child after the bracket list at
        /// <paramref name="childIndentCount"/> and applies both exterior edges of its start boundary.
        /// Authored inline starts stay inline unless required; the child interior remains unchanged.
        /// </summary>
        /// <example>
        /// For an accessor list at the indexer baseline with <c>newLineRequired = true</c>, declaration level 1:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int this[int i] {
        ///         get =&gt; i;
        ///     }
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     public int this[int i]
        ///     {
        ///         get =&gt; i;
        ///     }
        /// }
        /// </code>
        /// </example>
        private (IndexerDeclarationSyntax Node, bool Changed) ReformatChildStart(
            SyntaxNode child,
            uint childIndentCount,
            bool newLineRequired,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.ParameterList.CloseBracketToken, child],
                BoundaryLayout.Structural(childIndentCount, newLineRequired),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Normalizes the boundary from an arrow clause to the indexer semicolon. A standalone semicolon uses the
        /// indexer baseline; standalone or trailing multiline comments place it below them. Preserves child
        /// interiors, code-attached comment interiors and semicolon trailing trivia.
        /// Accessor-list indexers have no indexer terminator.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int this[int i]
        ///         =&gt; i
        ///
        ///             ;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     int this[int i]
        ///         =&gt; i
        ///     ;
        /// }
        /// </code>
        /// </example>
        private (IndexerDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ExpressionBody is null || node.SemicolonToken.IsMissing)
            {
                return (node, false);
            }

            SyntaxToken precedingToken = node.ExpressionBody.GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                precedingToken.ReformatBoundaryTrivia(
                    node.SemicolonToken,
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // Both edges belong to the indexer. Only the arrow clause's exterior trivia is replaced;
            // its interior and the semicolon's trailing comments keep their authored layout.
            if (trailingChanged)
            {
                node = node.ReplaceToken(precedingToken, precedingToken.WithTrailingTrivia(trailingTrivia));
            }

            if (leadingChanged)
            {
                node = node.WithSemicolonToken(node.SemicolonToken.WithLeadingTrivia(leadingTrivia));
            }

            return (node, trailingChanged || leadingChanged);
        }
    }

    extension(IndexerDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this indexer declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [Obsolete]  public  int  this [int i]  => i ;
        /// // After:
        /// [Obsolete] public int this[int i] => i;
        /// ]]></code></example>
        internal (IndexerDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this indexer declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ when left.Is(node.ThisKeyword) => InlineSeparator.None,
                _ when left.Is(node.ParameterList) => InlineSeparator.Space,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when left.Is(node.ExplicitInterfaceSpecifier) => InlineSeparator.None,
                _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                _ => null
            };
    }

    /// <summary>
    /// Multiline predictions read on the original indexer, before its parts are formatted: the header from its first
    /// token through the body, and the signature's type or bracket list.
    /// </summary>
    /// <example><c>int this[int
    ///     [] i] =&gt; 0;</c> predicts neither: the array type's break joins.</example>
    private readonly record struct HeaderPrediction(bool HeaderStaysMultiline, bool SignatureStaysMultiline);
}

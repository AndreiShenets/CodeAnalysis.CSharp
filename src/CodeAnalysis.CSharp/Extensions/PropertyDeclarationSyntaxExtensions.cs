using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PropertyDeclarationSyntaxExtensions
{
    extension(PropertyDeclarationSyntax node)
    {
        /// <summary>
        /// Formats property-owned header, attribute, accessor-list start, arrow/initializer start and terminator
        /// boundaries. Applies attribute and rightmost arrow/initializer width reductions first, then moves the name
        /// component, the type and finally modifiers from right to left as needed, remeasuring after each step.
        /// Header moves are skipped while a compact accessor list still shares the identifier's line, because they
        /// would only move the intact list below it. An initializer equals alone on its line first joins the token
        /// before it with one space at a whitespace-only boundary.
        /// Child interiors remain opaque; their formatters run only through ordinary rewriter traversal.
        /// </summary>
        /// <example>At declaration level 1, with max_line_length = 29 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static System.Int32 VeryLongPropertyName
        ///     {
        ///         get;
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     public static
        ///         System.Int32
        ///         VeryLongPropertyName
        ///     {
        ///         get;
        ///     }
        /// }
        /// </code></example>
        /// <example>At declaration level 1, with max_line_length = 16, the modifier line still exceeds the limit:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static string Value =&gt; @"a
        /// b";
        /// }
        /// // After:
        /// class C
        /// {
        ///     public
        ///         static
        ///         string
        ///         Value
        ///         =&gt; @"a
        /// b";
        /// }
        /// </code></example>
        internal (PropertyDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
            // keeps the header together, and width reductions stay with the header's own steps.
            bool typeStaysMultiline =
                node.Type.StaysMultiline(
                    options.WithoutLineLimit(),
                    indentationWalker,
                    cancellationToken
                );

            // A break inside a header part or the accessor list that its owners will join keeps the list inline.
            // Read without a maximum width, like the type: width reductions stay with the header's own steps,
            // which move a later part, such as an initializer, before a part to its left measures its line.
            bool headerPartWillBeMultiline =
                node.HasPartThatWillBeMultiline(
                    node.GetFirstHeaderToken(),
                    node.AccessorList?.GetLastToken() ?? node.Identifier,
                    options.WithoutLineLimit(),
                    indentationWalker,
                    cancellationToken
                );

            // An arrow expression whose only breaks its owners will join measures its line as joined.
            bool expressionJoins =
                node.ExpressionBody?.Expression.WillJoinToOneLine(options, indentationWalker, cancellationToken) == true;

            (PropertyDeclarationSyntax joinedNode, bool equalsJoined) =
                node.Initializer is { } initializer
                    ? node.JoinLoneEquals(initializer, cancellationToken)
                    : (node, false);

            (PropertyDeclarationSyntax result, bool changed) =
                joinedNode.ReformatStructure(
                    options,
                    indentCount,
                    typeStaysMultiline,
                    headerPartWillBeMultiline,
                    expressionJoins,
                    newLine,
                    cancellationToken
                );

            changed |= equalsJoined;

            // A compact list's own width expansion belongs to the accessor-list owner; header breaks
            // would only move the intact list below the header.
            if (result.HasCompactAccessorListOnHeaderLine(cancellationToken))
            {
                return (result, changed);
            }

            bool nameChanged = false;
            SyntaxToken name = result.GetNameToken();

            if (result.CanWrap(name, options, indentCount, cancellationToken))
            {
                (result, nameChanged) =
                    result.ReformatNamePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) =
                    result.ReformatStructure(
                        options,
                        indentCount,
                        typeStaysMultiline,
                        headerPartWillBeMultiline,
                        expressionJoins,
                        newLine,
                        cancellationToken
                    );
            }

            bool typeChanged = false;

            if (result.Modifiers.Count > 0
                && result.CanWrap(result.Type.GetFirstToken(), options, indentCount, cancellationToken)
            )
            {
                (result, typeChanged) =
                    result.ReformatTypePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) =
                    result.ReformatStructure(
                        options,
                        indentCount,
                        typeStaysMultiline,
                        headerPartWillBeMultiline,
                        expressionJoins,
                        newLine,
                        cancellationToken
                    );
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

                (result, _) =
                    result.ReformatStructure(
                        options,
                        indentCount,
                        typeStaysMultiline,
                        headerPartWillBeMultiline,
                        expressionJoins,
                        newLine,
                        cancellationToken
                    );

                modifiersChanged = true;
            }

            return (result, changed || nameChanged || typeChanged || modifiersChanged);
        }

        /// <summary>
        /// Establishes owned starts and the terminator before measuring header width, preserving child interiors.
        /// A multiline header or accessor list places the whole list at the property baseline; a fitting
        /// single-line list stays inline. An arrow clause whose expression starts on the arrow's line, or a compact
        /// initializer, moves intact to the continuation level when its starting line exceeds the limit; already
        /// separated expressions and multiline initializers keep their placement.
        /// Attributes are reconciled after actual placement makes the declaration multiline. The accessor list moves
        /// below when a break remains between header parts or a part stays multiline
        /// (<paramref name="headerPartWillBeMultiline"/>, predicted on the original declaration). An arrow expression
        /// that <paramref name="expressionJoins"/> measures its line as joined.
        /// </summary>
        /// <example>At declaration level 1 with max_line_length = 27:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int P { get; } = 1;
        /// }
        /// // After:
        /// class C
        /// {
        ///     public int P { get; }
        ///         = 1;
        /// }
        /// </code></example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
            bool headerPartWillBeMultiline,
            bool expressionJoins,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (PropertyDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, typeStaysMultiline, newLine, cancellationToken);

            (result, bool terminatorChanged) =
                result.ReformatSemicolonBoundary(options, indentCount, newLine, cancellationToken);

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            // Width order: a compact initializer moves first, then a compact accessor list that still overflows
            // moves below the header for its own expansion, before any header wrapping.
            bool initializerChanged = false;

            if (result.Initializer is { } initializer)
            {
                (result, initializerChanged) =
                    result.ReformatClausePlacement(
                        initializer,
                        options,
                        indentCount,
                        result.IsCompactClauseOverWidth(initializer, options, cancellationToken),
                        newLine,
                        cancellationToken
                    );
            }

            bool bodyChanged = false;

            if (result.AccessorList is { } accessorList)
            {
                (result, bodyChanged) =
                    result.ReformatAccessorListPlacement(
                        accessorList,
                        options,
                        indentCount,
                        headerPartWillBeMultiline
                            || result.HasBreakBetweenDirectParts(
                                result.GetFirstHeaderToken(),
                                accessorList.GetLastToken(),
                                cancellationToken
                            )
                            || accessorList.WillExpandForWidth(result, options, cancellationToken),
                        newLine,
                        cancellationToken
                    );
            }
            else if (result.ExpressionBody is { } expressionBody)
            {
                (result, bodyChanged) =
                    result.ReformatClausePlacement(
                        expressionBody,
                        options,
                        indentCount,
                        result.IsJoinedArrowClauseOverWidth(
                            expressionBody,
                            expressionJoins,
                            options,
                            cancellationToken
                        ),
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
                    || initializerChanged
                    || attributesReconciled
            );
        }

        /// <summary>
        /// Returns the first modifier, or the first type token when there are no modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input property: [System.Obsolete] public int P { get; }
        /// // Result: the public keyword token.
        /// // Input property: int P =&gt; 0;
        /// // Result: the int keyword token.
        /// </code>
        /// </example>
        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.Type.GetFirstToken();

        /// <summary>
        /// Returns the first token of the name component: the explicit-interface specifier when present,
        /// otherwise the identifier.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input property: int I.Value =&gt; 0;
        /// // Result: the I token of the specifier.
        /// // Input property: int Value =&gt; 0;
        /// // Result: the Value identifier.
        /// </code>
        /// </example>
        private SyntaxToken GetNameToken() =>
            node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;

        /// <summary>
        /// Checks whether a single-line accessor list still shares the identifier's line.
        /// Observes only the list's exterior span, not its accessors.
        /// </summary>
        /// <example>
        /// <code>
        /// // true:
        ///     public int P { get; set; }
        /// // false (multiline list):
        ///     public int P
        ///     {
        ///         get;
        ///     }
        /// // false (no accessor list):
        ///     public int P =&gt; 0;
        /// </code>
        /// </example>
        private bool HasCompactAccessorListOnHeaderLine(CancellationToken cancellationToken) =>
            node.AccessorList is { } accessorList
            && accessorList.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
            && node.Identifier.Span.ConnectsOnTheSameLineWith(
                accessorList.OpenBraceToken.Span,
                node.SyntaxTree,
                cancellationToken
            );

        /// <summary>
        /// Checks whether an arrow clause whose expression starts on the arrow's line begins on a line exceeding
        /// the limit within the property's measurement bounds, including trailing comments after the terminator.
        /// The expression may continue on later lines; an expression already separated from the arrow belongs to
        /// the clause's interior layout and is never moved by the property. An expression that
        /// <paramref name="expressionJoins"/> (spans lines only through breaks its owners will join) measures its
        /// line as joined.
        /// </summary>
        /// <example>With max_line_length = 27 at declaration level 1:
        /// <code>
        /// // true (32 columns including the comment):
        ///     public int P =&gt; 0; // suffix
        /// // true (the arrow line is 41 columns):
        ///     public string LongName =&gt; @"first
        /// second";
        /// // false (separated expression):
        ///     string Text =&gt;
        ///         "An indivisible string longer than the configured limit";
        /// // true at max_line_length = 26 (the joined line "    bool P =&gt; !F(1 + 1, 2 + 2);" is 32 columns):
        ///     bool P =&gt; !
        ///         F(1 + 1, 2 + 2);
        /// </code>
        /// </example>
        private bool IsJoinedArrowClauseOverWidth(
            ArrowExpressionClauseSyntax clause,
            bool expressionJoins,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            clause.ArrowToken.Span.ConnectsOnTheSameLineWith(
                clause.Expression.GetFirstToken().Span,
                node.SyntaxTree,
                cancellationToken
            )
            && (
                expressionJoins
                    ? node.IsJoinedMaxLineLengthExceeded(
                        options,
                        clause.ArrowToken,
                        clause.Expression.GetLastToken(),
                        cancellationToken
                    )
                    : node.IsMaxLineLengthExceeded(options, clause.ArrowToken, cancellationToken)
            );

        /// <summary>
        /// Checks whether a single-line initializer starts on a line exceeding the limit within the property's
        /// measurement bounds. A multiline initializer keeps its placement; its interior has its own owner.
        /// </summary>
        /// <example>With max_line_length = 27 at declaration level 1:
        /// <code>
        /// // true (30 columns):
        ///     public int P { get; } = 1;
        /// // false (multiline initializer):
        ///     public string Text { get; } = @"first
        /// second";
        /// </code>
        /// </example>
        private bool IsCompactClauseOverWidth(
            SyntaxNode clause,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            clause.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
            && node.IsMaxLineLengthExceeded(options, clause.GetFirstToken(), cancellationToken);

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
        /// Normalizes direct header-component boundaries at one level beyond the property baseline.
        /// A separated identifier after an explicit-interface specifier uses one level beyond the specifier's
        /// starting line instead. Preserves component interiors, the specifier's terminal dot and inline spacing.
        /// Multiline ordinary types separate from modifiers and the name component. RefType keeps its existing
        /// host-relative keyword layout; its authored breaks do not select ordinary type separation.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C : I
        /// {
        ///     int
        ///         I
        ///             .
        /// Second =&gt; 0;
        /// }
        /// // After (Changed = true):
        /// class C : I
        /// {
        ///     int
        ///         I
        ///             .
        ///             Second =&gt; 0;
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
        ///         > Value => null;
        /// }
        /// // After:
        /// class C
        /// {
        ///     public
        ///         System.Collections.Generic.List<
        ///             int
        ///         >
        ///         Value => null;
        /// }
        /// ]]></code></example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatHeader(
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

            List<SyntaxNodeOrToken> components =
                [
                    .. node.Modifiers,
                    node.Type,
                    node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.Identifier
                ];

            (PropertyDeclarationSyntax newNode, bool changed) =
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
                typeComponents.Add(node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.Identifier);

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

            if (node.ExplicitInterfaceSpecifier is null)
            {
                return (node, changed || headerStartChanged);
            }

            // The specifier's starting line is the property line or an ordinary continuation line.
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

            (newNode, bool identifierChanged) =
                node.ReformatBoundaries(
                    [node.ExplicitInterfaceSpecifier, node.Identifier],
                    BoundaryLayout.Structural(indentCount: specifierIndentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (newNode, changed || headerStartChanged || identifierChanged);
        }

        /// <summary>
        /// Breaks before the name component at one level beyond the property baseline.
        /// An explicit-interface specifier moves with the identifier; type and specifier interiors remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int P { get; }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public int
        ///         P { get; }
        /// }
        /// </code>
        /// </example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatNamePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Type, node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.Identifier],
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
        ///     public static int P { get; }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public static
        ///         int P { get; }
        /// }
        /// </code>
        /// </example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatTypePlacement(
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
        /// class C
        /// {
        ///     public static
        ///         int P { get; }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public
        ///         static
        ///         int P { get; }
        /// }
        /// </code>
        /// </example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatModifierPlacement(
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
        /// Places the immediate accessor-list child at the property baseline and applies both exterior edges
        /// of the identifier/list boundary. Accessor-list interiors remain with their own owner.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c>, declaration level 1 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int P {
        ///         get;
        ///     }
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     public int P
        ///     {
        ///         get;
        ///     }
        /// }
        /// </code>
        /// </example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatAccessorListPlacement(
            AccessorListSyntax accessorList,
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Identifier, accessorList],
                BoundaryLayout.Structural(indentCount, newLineRequired),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Places an immediate arrow-clause or initializer child at one level beyond the property baseline and
        /// applies both exterior edges of its start boundary. Authored inline starts stay inline unless required;
        /// the clause interior, including its arrow/expression or equals/value boundary, remains unchanged.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c>, declaration level 1 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int Arrow =&gt; 123;
        ///     public int P { get; } = 1;
        /// }
        /// // After applying this operation to each clause (Changed = true):
        /// class C
        /// {
        ///     public int Arrow
        ///         =&gt; 123;
        ///     public int P { get; }
        ///         = 1;
        /// }
        /// </code>
        /// </example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatClausePlacement(
            SyntaxNode clause,
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [clause.GetFirstToken().GetPreviousToken(), clause],
                BoundaryLayout.Structural(indentCount + 1, newLineRequired),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Normalizes the boundary from an arrow clause or initializer to the property semicolon.
        /// A standalone semicolon uses the property baseline; standalone or trailing multiline comments place it below
        /// them. Preserves child interiors, code-attached comment interiors and semicolon trailing trivia.
        /// Accessor-list properties without an initializer have no property terminator.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public int P { get; }
        ///         = 1
        ///
        ///             ;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     public int P { get; }
        ///         = 1
        ///     ;
        /// }
        /// </code>
        /// </example>
        private (PropertyDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxNode? preceding = (SyntaxNode?)node.Initializer ?? node.ExpressionBody;

            if (preceding is null || node.SemicolonToken.IsMissing)
            {
                return (node, false);
            }

            SyntaxToken precedingToken = preceding.GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                precedingToken.ReformatBoundaryTrivia(
                    node.SemicolonToken,
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // Both edges belong to the property. Only the preceding child's exterior trivia is replaced;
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

    extension(PropertyDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this property declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  public  static  int  P  { get; }  = 1 ;
        /// // After:
        /// [A][B(false)] public static int P { get; } = 1;
        /// ]]></code></example>
        internal (PropertyDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this property declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.AccessorList) => InlineSeparator.Space,
                _ when left.Is(node.Initializer) => InlineSeparator.None,
                _ when left.Is(node.ExplicitInterfaceSpecifier) => InlineSeparator.None,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.Is(node.Type) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}

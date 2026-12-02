using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MethodDeclarationSyntaxExtensions
{
    extension(MethodDeclarationSyntax node)
    {
        /// <summary>
        /// Formats method-owned header, attribute, constraint-start, body-start and terminator boundaries.
        /// Applies body and section width reductions, then moves the name, the return type and modifiers
        /// after the first one, right to left, as needed.
        /// A fitting prefix through a compact nonempty parameter opener leaves header placement unchanged
        /// for the parameter owner's independent chopping; it does not force or remember that chopping.
        /// Child interiors remain opaque; their formatters run only through ordinary rewriter traversal.
        /// </summary>
        /// <example>At declaration level 1, with max_line_length = 25 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static void M() { }
        /// }
        /// // After:
        /// class C
        /// {
        ///     public static void
        ///         M()
        ///     { }
        /// }
        /// </code></example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            uint parameterListIndentCount = indentationWalker.GetIndentCount(node.ParameterList);

            // Read on the registered node, without a maximum width: a header that spans lines only through breaks its
            // parts' owners will join, such as Task / <int>, keeps its arrow or compact body.
            bool headerStaysMultiline =
                node.IsMultilineByDirectParts(
                    options.WithoutLineLimit(),
                    indentationWalker,
                    cancellationToken
                );

            // Predicted on the original clause: a clause whose expression will become multiline is not compact. Width
            // only makes it multiline when the clause, moved intact to the header baseline + 1, still does not fit.
            // After a multiline signature the clause moves intact to its own line, where the clause's own width
            // reductions apply, so its current line does not decide.
            bool expressionBodyWillBeMultiline =
                node.ExpressionBody is { } clause
                && (
                    clause.WillBeMultiline(
                        options.WithoutLineLimit(),
                        indentationWalker,
                        cancellationToken
                    )
                    || (
                        !(headerStaysMultiline && node.HasMultilineSignature(cancellationToken))
                        && !node.FitsIntactClause(clause, options, indentCount + 1, cancellationToken)
                        && clause.WillBeMultiline(options, indentationWalker, cancellationToken)
                    )
                );

            // A return type its own rules will expand, such as a tuple over the compact threshold, separates before its
            // interior is placed, so the interior starts at the separated level. Asked without a maximum width, the
            // type's width reductions stay right to left after the header's.
            bool returnTypeWillBeMultiline =
                node.ReturnType.WillBeMultiline(
                    options.WithoutLineLimit(),
                    indentationWalker,
                    cancellationToken
                );


            // A return type whose only breaks its owners will join is measured on its joined line.
            bool returnTypeJoins = node.ReturnType.WillJoinToOneLine(options, indentationWalker, cancellationToken);

            (MethodDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, parameterListIndentCount, expressionBodyWillBeMultiline, returnTypeWillBeMultiline, newLine, cancellationToken, headerStaysMultiline);

            (result, bool sectionChanged) =
                result.ReformatConstraintSectionForWidth(
                    result.ConstraintClauses,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken
                );

            if (sectionChanged)
            {
                (result, _) = result.ReformatStructure(options, indentCount, parameterListIndentCount, expressionBodyWillBeMultiline, returnTypeWillBeMultiline, newLine, cancellationToken);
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
                return (result, changed || sectionChanged);
            }

            // A trailing arrow whose expression will be multiline moves that expression below it first, from the
            // right; header parts move only when the line through the arrow still exceeds width.
            if (expressionBodyWillBeMultiline
                && result.ExpressionBody is { } expressionBody
                && result.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                    expressionBody.ArrowToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                && !result.IsMaxLineLengthExceeded(
                    options,
                    result.GetFirstHeaderToken(),
                    indentCount,
                    expressionBody.ArrowToken,
                    cancellationToken
                )
            )
            {
                return (result, changed || sectionChanged);
            }

            bool nameChanged = false;
            SyntaxToken name = result.ExplicitInterfaceSpecifier?.GetFirstToken() ?? result.Identifier;

            if (result.CanWrap(name, returnTypeJoins, options, indentCount, cancellationToken))
            {
                (result, nameChanged) =
                    result.ReformatNamePlacement(options, indentCount, newLine, cancellationToken);

                // The parameter list now continues the moved name's line, one level in.
                if (nameChanged)
                {
                    parameterListIndentCount = indentCount + 1;
                }

                (result, _) = result.ReformatStructure(options, indentCount, parameterListIndentCount, expressionBodyWillBeMultiline, returnTypeWillBeMultiline, newLine, cancellationToken);
            }

            bool returnTypeChanged = false;

            if (result.Modifiers.Count > 0
                && result.CanWrap(result.ReturnType.GetFirstToken(), returnTypeJoins, options, indentCount, cancellationToken)
            )
            {
                (result, returnTypeChanged) =
                    result.ReformatReturnTypePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, parameterListIndentCount, expressionBodyWillBeMultiline, returnTypeWillBeMultiline, newLine, cancellationToken);
            }

            bool modifiersChanged = false;

            // Modifiers wrap only once the return type no longer shares the first header line.
            bool returnTypeSeparated =
                result.Modifiers.Count > 0
                && !result.Modifiers[result.Modifiers.Count - 1]
                    .Span
                    .ConnectsOnTheSameLineWith(result.ReturnType.GetFirstToken().Span, result.SyntaxTree, cancellationToken);

            for (int index = result.Modifiers.Count - 1; returnTypeSeparated && index > 0; index--)
            {
                if (!result.CanWrap(result.Modifiers[index], returnTypeJoins, options, indentCount, cancellationToken))
                {
                    continue;
                }

                (result, _) =
                    result.ReformatModifierPlacement(index, options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, parameterListIndentCount, expressionBodyWillBeMultiline, returnTypeWillBeMultiline, newLine, cancellationToken);
                modifiersChanged = true;
            }

            return (result, changed || sectionChanged || nameChanged || returnTypeChanged || modifiersChanged);
        }

        /// <summary>
        /// Establishes owned starts and terminators before measuring width, preserving child interiors.
        /// Places the whole block or arrow clause without formatting its interior; attributes are reconciled
        /// after actual body placement makes the declaration multiline. A compact arrow clause moves intact
        /// when its current line exceeds the limit; an already separated expression keeps its clause placement.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     void M<T>()
        ///         where T : class { }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M<T>()
        ///         where T : class
        ///     { }
        /// }
        /// ]]></code></example>
        private (MethodDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            uint parameterListIndentCount,
            bool expressionBodyWillBeMultiline,
            bool returnTypeWillBeMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool headerStaysMultiline = true
        )
        {
            (MethodDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken, returnTypeWillBeMultiline);

            bool terminatorChanged = false;

            if (result.Body is null)
            {
                (result, terminatorChanged) =
                    result.ReformatSemicolonBoundary(options, indentCount, newLine, cancellationToken);
            }

            (result, bool attributesChanged) =
                result.ReformatAttributePlacement(options, indentCount, newLine, cancellationToken);

            bool bodyChanged = false;

            // A header that spans lines only through breaks its parts will join measures as joined.
            bool joinedHeader = !headerStaysMultiline && result.HasMultilineHeaderOrBody(cancellationToken);

            if (result.Body is not null)
            {
                bool separate =
                    (headerStaysMultiline && result.HasMultilineHeaderOrBody(cancellationToken))
                    || (
                        joinedHeader
                            ? result.GetFirstHeaderToken()
                                .IsJoinedMaxLineLengthExceeded(result.Body.GetLastToken(), options, cancellationToken)
                            : result.IsMaxLineLengthExceeded(options, result.Body.GetFirstToken(), cancellationToken)
                    );

                (result, bodyChanged) =
                    result.ReformatBodyPlacement(options, indentCount, separate, newLine, cancellationToken);
            }
            else if (result.ExpressionBody is not null)
            {
                // An already separated expression belongs to the clause's interior layout.
                // Move a compact clause intact before considering earlier header boundaries.
                // After a multiline signature, it continues the line where the parameter list starts.
                bool multilineSignature = headerStaysMultiline && result.HasMultilineSignature(cancellationToken);

                bool compactClause =
                    result.ExpressionBody.ArrowToken.Span.ConnectsOnTheSameLineWith(
                        result.ExpressionBody.Expression.GetFirstToken().Span,
                        result.SyntaxTree,
                        cancellationToken
                    )
                    && !expressionBodyWillBeMultiline;

                bool joinableClause = !result.ExpressionBody.Span.IsSingleLine(result.SyntaxTree, cancellationToken);

                SyntaxToken joinedEnd =
                    result.SemicolonToken.RawKind != 0
                        ? result.SemicolonToken
                        : result.ExpressionBody.GetLastToken();

                bool separate =
                    result.HasExpandedConstraintSection(cancellationToken)
                    || (
                        compactClause
                        && (
                            multilineSignature
                            || (
                                joinedHeader || joinableClause
                                    ? result.IsJoinedMaxLineLengthExceeded(
                                        options,
                                        joinedHeader
                                            ? result.GetFirstHeaderToken()
                                            : result.ExpressionBody.ArrowToken,
                                        joinedEnd,
                                        cancellationToken
                                    )
                                    : result.IsMaxLineLengthExceeded(
                                        options,
                                        result.ExpressionBody.GetFirstToken(),
                                        cancellationToken
                                    )
                            )
                        )
                    );

                (result, bodyChanged) =
                    result.ReformatExpressionBodyPlacement(
                        options,
                        multilineSignature ? parameterListIndentCount : indentCount,
                        separate,
                        newLine,
                        cancellationToken
                    );

                // A parameter list whose line still exceeds once the arrow moves will chop as a child, so the arrow
                // already continues the line where the list starts.
                if (!multilineSignature
                    && result.ParameterList.Parameters.Count > 0
                    && result.ParameterList.OpenParenToken.IsMaxLineLengthExceeded(options, cancellationToken)
                )
                {
                    (result, bool predictedChanged) =
                        result.ReformatExpressionBodyPlacement(
                            options,
                            parameterListIndentCount,
                            compactClause,
                            newLine,
                            cancellationToken
                        );

                    bodyChanged |= predictedChanged;
                }
            }

            (result, bool attributesReconciled) =
                result.ReformatAttributePlacement(options, indentCount, newLine, cancellationToken);

            return (
                result,
                headerChanged
                    || terminatorChanged
                    || attributesChanged
                    || bodyChanged
                    || attributesReconciled
            );
        }

        /// <summary>Resolves clause starts one level beyond the actual method identifier's baseline.</summary>
        /// <example>At declaration level 1, an inline identifier gives section level 2; an identifier below an
        /// already-continued explicit-interface specifier gives section level 4.</example>
        private uint GetSectionIndentCount(uint indentCount, CancellationToken cancellationToken) =>
            node.GetIdentifierIndentCount(indentCount, cancellationToken) + 1;

        /// <summary>
        /// Resolves the identifier's target baseline from the owned header start and the specifier's exterior
        /// first/last tokens. A separately placed identifier or terminal dot adds one level to the specifier's
        /// starting line, independently of descendant name lines. Does not inspect or change name interiors.
        /// </summary>
        /// <example>At declaration level 1, M uses level 3 in both headers:
        /// <code><![CDATA[
        /// class C : I
        /// {
        ///     void
        ///         I.
        ///             M() { }
        /// }
        /// class C : I
        /// {
        ///     void
        ///         I
        ///             .M() { }
        /// }
        /// ]]></code></example>
        private uint GetIdentifierIndentCount(uint indentCount, CancellationToken cancellationToken)
        {
            SyntaxToken name = node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;

            bool continuedName =
                !node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(name.Span, node.SyntaxTree, cancellationToken);

            bool specifiedContinuation =
                node.ExplicitInterfaceSpecifier is { } specifier
                && (
                    node.Identifier.IsLeading(cancellationToken)
                    || specifier.GetLastToken().IsLeading(cancellationToken)
                );

            return indentCount + (continuedName ? 1u : 0u) + (specifiedContinuation ? 1u : 0u);
        }

        /// <summary>
        /// Tests only the line that moving this still-inline component can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// A component after code not wider than one indentation level stays, since moving it gains no width.
        /// When <paramref name="returnTypeJoins"/>, a line the return type shares is measured with the type joined.
        /// </summary>
        /// <example>An overlong name line returns true; an over-indented otherwise fitting line returns false.
        /// At max_line_length = 24, the name in <c>System.⏎Func&lt;int&gt; M() =&gt;</c> returns true: the joined
        /// line <c>    System.Func&lt;int&gt; M() =&gt;</c> is 26 columns.</example>
        private bool CanWrap(
            SyntaxToken first,
            bool returnTypeJoins,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                || first.FollowsNarrowLeftPart(options, cancellationToken)
            )
            {
                return false;
            }

            if (returnTypeJoins
                && node.IsJoinedPartLineExceeded(options, first, node.ReturnType, cancellationToken) is { } joinedExceeded
            )
            {
                return joinedExceeded;
            }

            if (!node.IsMaxLineLengthExceeded(options, first, cancellationToken))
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
        /// Returns the first modifier, or the first return-type token when there are no modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input method: [System.Obsolete] public void M() { }
        /// // Result: the public keyword token.
        /// // Input method: int M() => 0;
        /// // Result: the int keyword token.
        /// ]]></code>
        /// </example>
        internal SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.ReturnType.GetFirstToken();

        /// <summary>
        /// Applies whole-sequence exterior attribute placement, including the declaration-multiline trigger.
        /// Preserves attribute interiors/grouping and all other header and body boundaries.
        /// </summary>
        /// <example>
        /// Four-space indentation and indentCount = 1, applying only the attribute/header boundary:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     [System.Obsolete] void M()
        ///     { }
        /// }
        /// // After:
        /// class C
        /// {
        ///     [System.Obsolete]
        ///     void M()
        ///     { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatAttributePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatAttributeSequence(
                options,
                indentCount,
                newLine,
                cancellationToken,
                node.AttributeLists.Count > 0
                    ? node.HasMultilineHeaderOrBody(cancellationToken)
                    : null
            );

        /// <summary>
        /// Checks whether the source span from the first header token through the method terminator crosses lines,
        /// classifying the parameter list and constraints as after their own joins.
        /// Excludes attributes and trivia after the terminator; does not predict future child expansion.
        /// </summary>
        /// <example>
        /// <code>
        /// // true:
        /// class C
        /// {
        ///     void M()
        ///     { }
        /// }
        /// // false:
        /// class C
        /// {
        ///     void M() { }
        /// }
        /// // false: the empty parameter interior joins on its own
        /// class C
        /// {
        ///     void M(
        ///     ) { }
        /// }
        /// </code>
        /// </example>
        internal bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            TextSpan span = TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End);

            return span.IsMultilineAfterJoins(
                node.ParameterList,
                node.ConstraintClauses,
                node.SyntaxTree,
                cancellationToken
            );
        }

        /// <summary>
        /// Checks whether any constraint's <c>where</c> keyword starts on a different line from its preceding code token.
        /// Comments between those tokens do not hide an authored constraint-section break.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // true:
        /// class C
        /// {
        ///     void M<T>()
        ///         where T : class { }
        /// }
        /// // false:
        /// class C
        /// {
        ///     void M<T>() where T : class { }
        /// }
        /// ]]></code>
        /// </example>
        internal bool HasExpandedConstraintSection(CancellationToken cancellationToken) =>
            node.ConstraintClauses.Any(
                clause =>
                    !clause.WhereKeyword
                        .GetPreviousToken()
                        .Span
                        .ConnectsOnTheSameLineWith(
                            clause.WhereKeyword.Span,
                            node.SyntaxTree,
                            cancellationToken
                        )
            );

        /// <summary>
        /// Joins a whitespace-separated parameter opener, then normalizes direct header-component boundaries and
        /// places constraint clauses as one section. Preserves component interiors and inline spacing; does not format parameter-list interiors or move the body.
        /// A multiline ordinary return type separates from modifiers and the name. RefType keeps its existing
        /// host-relative keyword layout instead of treating authored ref/readonly breaks as this trigger.
        /// </summary>
        /// <remarks>
        /// Ordinary continuations use <paramref name="indentCount"/> plus one. Constraint expansion follows
        /// authored breaks, preceding header or clause shape, or clause count; width processing is a separate step.
        /// </remarks>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public
        /// static void M() { }
        /// }
        /// // After (Changed = true; body placement is a separate operation):
        /// class C
        /// {
        ///     public
        ///         static void M() { }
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
        ///         > M() => null;
        /// }
        /// // After:
        /// class C
        /// {
        ///     public
        ///         System.Collections.Generic.List<
        ///             int
        ///         >
        ///         M() => null;
        /// }
        /// ]]></code></example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool returnTypeWillBeMultiline = false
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

            (node, bool openerJoined) = node.JoinListOpeners(cancellationToken);
            headerStartChanged |= openerJoined;

            List<SyntaxNodeOrToken> components = [.. node.Modifiers, node.ReturnType];

            if (node.ExplicitInterfaceSpecifier is not null)
            {
                components.Add(node.ExplicitInterfaceSpecifier);
            }

            if (node.ExplicitInterfaceSpecifier is null)
            {
                components.Add(node.Identifier);

                if (node.TypeParameterList is not null)
                {
                    components.Add(node.TypeParameterList);
                }

                components.Add(node.ParameterList);
            }

            (MethodDeclarationSyntax newNode, bool changed) =
                node.ReformatBoundaries(
                    components,
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            node = newNode;
            changed |= headerStartChanged;

            if (node.ReturnType is not RefTypeSyntax
                && returnTypeWillBeMultiline
            )
            {
                List<SyntaxNodeOrToken> typeComponents = [];

                if (node.Modifiers.Count > 0)
                {
                    typeComponents.Add(node.Modifiers.Last());
                }

                typeComponents.Add(node.ReturnType);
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

            if (node.ExplicitInterfaceSpecifier is not null)
            {
                (newNode, bool nameChanged) =
                    node.ReformatSpecifiedName(options, indentCount, newLine, cancellationToken);

                node = newNode;
                changed |= nameChanged;
            }

            if (node.ConstraintClauses.Count == 0)
            {
                return (node, changed);
            }

            // Normalize the preceding header first: introduced comment breaks also require expansion.
            // Every clause shares the identifier's continuation baseline; interiors remain delegated.

            (newNode, bool constraintsChanged) =
                node.ReformatConstraintSection(
                    node.ConstraintClauses,
                    node.GetFirstHeaderToken(),
                    node.ParameterList,
                    node.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken,
                    node.ParameterList
                );

            return (newNode, changed || constraintsChanged);
        }

        /// <summary>
        /// Joins the type-parameter opener to the identifier and the parameter opener to the identifier or
        /// type-parameter closer with no separator when only whitespace separates them. Non-whitespace trivia
        /// protects separation; list interiors are unchanged.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Before:
        ///     void M
        ///         <T>
        ///
        ///     (T value) { }
        /// // After:
        ///     void M<T>(T value) { }
        /// // Before and After (unchanged: the comment protects the opener):
        ///     void M<T> // parameters
        ///         (T value) { }
        /// ]]></code></example>
        private (MethodDeclarationSyntax Node, bool Changed) JoinListOpeners(CancellationToken cancellationToken)
        {
            (MethodDeclarationSyntax result, bool typeParametersJoined) =
                node.JoinListOpener(node.Identifier, node.TypeParameterList, cancellationToken);

            (result, bool parametersJoined) =
                result.JoinListOpener(
                    result.TypeParameterList?.GreaterThanToken ?? result.Identifier,
                    result.ParameterList,
                    cancellationToken
                );

            return (result, typeParametersJoined || parametersJoined);
        }

        /// <summary>
        /// Normalizes the specifier/identifier boundary one level beyond the specifier's starting line,
        /// without joining or width splitting. A detached parameter opener follows the current identifier
        /// or type-parameter component's baseline; type-parameter opener placement keeps its ordinary
        /// header continuation. Only component exterior trivia changes, never specifier or list interiors.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C : I
        /// {
        ///     void
        ///         I.
        /// M // detached
        /// (
        ///                 int value
        ///             )
        ///     { }
        /// }
        /// // After (the parameter interior and closer remain list-owned):
        /// class C : I
        /// {
        ///     void
        ///         I.
        ///             M // detached
        ///             (
        ///                 int value
        ///             )
        ///     { }
        /// }
        /// ]]></code></example>
        private (MethodDeclarationSyntax Node, bool Changed) ReformatSpecifiedName(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ExplicitInterfaceSpecifierSyntax specifier =
                node.ExplicitInterfaceSpecifier ?? throw new InvalidOperationException();

            uint specifierIndentCount =
                indentCount
                + (
                    node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                        specifier.GetFirstToken().Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                        ? 0u
                        : 1u
                );

            (MethodDeclarationSyntax result, bool identifierChanged) =
                node.ReformatBoundaries(
                    [specifier, node.Identifier],
                    BoundaryLayout.Structural(specifierIndentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool typeParametersChanged = false;

            if (result.TypeParameterList is not null)
            {
                (result, typeParametersChanged) =
                    result.ReformatBoundaries(
                        [result.Identifier, result.TypeParameterList],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            uint listIndentCount =
                result.TypeParameterList?.IsLeading(cancellationToken) == true
                    ? indentCount + 1
                    : result.GetIdentifierIndentCount(indentCount, cancellationToken);

            (result, bool parametersChanged) =
                result.ReformatBoundaries(
                    [result.TypeParameterList?.AsSyntaxNodeOrToken() ?? result.Identifier, result.ParameterList],
                    BoundaryLayout.Structural(listIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, identifierChanged || typeParametersChanged || parametersChanged);
        }

        /// <summary>
        /// Breaks before the method-name component at one level beyond the method baseline.
        /// An explicit-interface specifier moves with the name; return-type and attached-list interiors remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public void M() { }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public void
        ///         M() { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatNamePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.ReturnType, node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.Identifier],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Breaks between the final modifier and the return type at header-continuation indentation.
        /// Returns the original method with <c>Changed = false</c> when no modifier precedes the type.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static void M() { }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public static
        ///         void M() { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatReturnTypePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.Modifiers.Count == 0
                ? (node, false)
                : node.ReformatBoundaries(
                    [node.Modifiers.Last(), node.ReturnType],
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Breaks before the modifier at <paramref name="index"/> at header-continuation indentation.
        /// Callers never pass the first modifier, which keeps the declaration's first line.
        /// </summary>
        /// <example>
        /// With <c>index = 2</c>, four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     protected internal static
        ///         void Run() { }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     protected internal
        ///         static
        ///         void Run() { }
        /// }
        /// </code>
        /// </example>
        private (MethodDeclarationSyntax Node, bool Changed) ReformatModifierPlacement(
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
        /// Places the immediate block child and applies both exterior edges of the header/body boundary.
        /// Block interiors remain unchanged and are formatted separately by the block owner.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c>, declaration level 1 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M() { }
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     void M()
        ///     { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.GetLastHeaderSyntaxNode().AsSyntaxNodeOrToken(), node.Body ?? throw new InvalidOperationException()],
                BoundaryLayout.Structural(indentCount, newLineRequired),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Tests whether a single-line arrow clause, moved intact to <paramref name="indentCount"/>, fits with the
        /// declaration's semicolon. Equality fits.
        /// </summary>
        /// <example>With max_line_length = 120 at declaration level 1, for a clause of 100 columns with its
        /// semicolon: true at level 2 (108 columns). With max_line_length = 35, for <c>=&gt; -await
        /// Task.FromResult(1);</c> (29 columns): false at level 2 (37 columns).</example>
        private bool FitsIntactClause(
            ArrowExpressionClauseSyntax clause,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            long indentWidth = (long)indentCount * options.IndentSize;
            SyntaxToken last = node.SemicolonToken.RawKind != 0 ? node.SemicolonToken : clause.GetLastToken();

            return indentWidth < options.MaxLineLength
                && (
                    clause.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
                        ? !clause.ArrowToken.IsSyntaxWidthExceeded(
                            last,
                            (uint)(options.MaxLineLength - indentWidth),
                            options.IndentSize,
                            cancellationToken
                        )
                        : !clause.ArrowToken.IsJoinedSyntaxWidthExceeded(
                            last,
                            (uint)(options.MaxLineLength - indentWidth),
                            options.IndentSize,
                            cancellationToken
                        )
                );
        }

        /// <summary>
        /// Places the immediate arrow-clause child and applies both exterior edges of the header/body boundary.
        /// Leaves the clause interior, including its arrow/expression boundary, unchanged.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c>, declaration level 1 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M() =&gt; 0;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     int M()
        ///         =&gt; 0;
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatExpressionBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.GetLastHeaderSyntaxNode().AsSyntaxNodeOrToken(), node.ExpressionBody ?? throw new InvalidOperationException()],
                BoundaryLayout.Structural(indentCount + 1, newLineRequired),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Normalizes the boundary from an expression body or a bodyless method's final header part to its semicolon.
        /// Places the semicolon below trailing multiline comments at the method baseline; otherwise preserves authored placement.
        /// Preserves child interiors, code-attached comment interiors, and semicolon trailing trivia.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M() =&gt; 0
        ///
        ///         ;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     int M() =&gt; 0
        ///     ;
        /// }
        /// </code>
        /// The same baseline applies after a bodyless method's final header part:
        /// <code>
        /// // Before:
        /// abstract class C
        /// {
        ///     public abstract int M() /* header
        ///  unchanged */ ;
        /// }
        /// // After (Changed = true):
        /// abstract class C
        /// {
        ///     public abstract int M() /* header
        ///  unchanged */
        ///     ;
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken precedingToken =
                node.ExpressionBody?.GetLastToken() ?? node.GetLastHeaderSyntaxNode().GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                precedingToken.ReformatBoundaryTrivia(
                    node.SemicolonToken,
                    // A standalone terminator closes the method at its header baseline.
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // Both edges belong to the method. Only the preceding child's exterior trivia is replaced;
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

        /// <summary>
        /// Returns the final immediate constraint clause, or the parameter list when no constraint exists.
        /// Its exterior last token supplies the body/terminator boundary without inspecting clause interiors.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input method: void M<T>() where T : class, new() { }
        /// // Result: the whole where T : class, new() clause.
        /// // Input method: void M(int value) { }
        /// // Result: the (int value) parameter-list node.
        /// ]]></code>
        /// </example>
        internal SyntaxNode GetLastHeaderSyntaxNode() =>
            (SyntaxNode?)node.ConstraintClauses.LastOrDefault() ?? node.ParameterList;
    }

    extension(MethodDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this method declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B]  static  @C  @M <T> ()  where T : class  => null ;
        /// // After:
        /// [A][B] static @C @M<T>() where T : class => null;
        /// ]]></code></example>
        internal (MethodDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this method declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ReturnType) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when left.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when left.Is(node.ExplicitInterfaceSpecifier) => InlineSeparator.None,
                _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
                _ when right.Is(node.ReturnType) => InlineSeparator.Space,
                _ when right.Is(node.Body) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}

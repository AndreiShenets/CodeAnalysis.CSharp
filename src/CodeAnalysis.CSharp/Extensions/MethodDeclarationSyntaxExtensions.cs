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
        /// Applies body and section width reductions before requesting compact parameter-list formatting,
        /// then moves the name and return type as needed. Authored multiline children retain their own
        /// formatters and diagnostics; ordinary traversal applies their interiors after owned placement.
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
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (MethodDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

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
                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            bool parametersChanged = false;

            if (result.ParameterList.Span.IsSingleLine(result.SyntaxTree, cancellationToken))
            {
                (result, parametersChanged) =
                    result.ReformatParameters(options, indentCount, newLine, cancellationToken);
            }

            if (parametersChanged)
            {
                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            bool nameChanged = false;
            SyntaxToken name = result.ExplicitInterfaceSpecifier?.GetFirstToken() ?? result.Identifier;

            if (result.CanWrap(name, options, cancellationToken))
            {
                (result, nameChanged) =
                    result.ReformatNamePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            bool returnTypeChanged = false;

            if (result.Modifiers.Count > 0
                && result.CanWrap(result.ReturnType.GetFirstToken(), options, cancellationToken)
            )
            {
                (result, returnTypeChanged) =
                    result.ReformatReturnTypePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            return (result, changed || sectionChanged || parametersChanged || nameChanged || returnTypeChanged);
        }

        /// <summary>
        /// Establishes owned starts and terminators before measuring width, preserving child interiors.
        /// Delegates only the existing arrow/expression operation, supplying the method's continuation baseline;
        /// attributes are reconciled after actual body placement makes the declaration multiline.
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
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (MethodDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            bool terminatorChanged = false;

            if (result.Body is null)
            {
                (result, terminatorChanged) =
                    result.ReformatSemicolonBoundary(options, indentCount, newLine, cancellationToken);
            }

            (result, bool attributesChanged) =
                result.ReformatAttributePlacement(options, indentCount, newLine, cancellationToken);

            bool bodyChanged = false;
            bool expressionChanged = false;

            if (result.Body is not null)
            {
                bool separate =
                    result.HasMultilineHeaderOrBody(cancellationToken)
                    || result.IsMaxLineLengthExceeded(options, result.Body.GetFirstToken(), cancellationToken);

                (result, bodyChanged) =
                    result.ReformatBodyPlacement(options, indentCount, separate, newLine, cancellationToken);
            }
            else if (result.ExpressionBody is not null)
            {
                (result, bodyChanged) =
                    result.ReformatExpressionBodyPlacement(
                        options,
                        indentCount,
                        result.HasExpandedConstraintSection(cancellationToken),
                        newLine,
                        cancellationToken
                    );

                ArrowExpressionClauseSyntax body = result.ExpressionBody!;
                bool leadingArrow = body.GetFirstToken().IsLeading(cancellationToken);

                bool separateExpression =
                    !leadingArrow
                    && (
                        result.HasMultilineHeaderOrBody(cancellationToken)
                        || result.IsMaxLineLengthExceeded(options, body.GetFirstToken(), cancellationToken)
                    );

                (ArrowExpressionClauseSyntax expressionBody, expressionChanged) =
                    body.Reformat(
                        options,
                        indentCount + 1,
                        leadingArrow,
                        separateExpression,
                        newLine,
                        cancellationToken
                    );

                if (expressionChanged)
                {
                    result = result.WithExpressionBody(expressionBody);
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
                    || expressionChanged
                    || attributesReconciled
            );
        }

        /// <summary>
        /// Requests the existing parameter-list owner's width operation after method body and section placement.
        /// Supplies the attached component's start baseline, or the flat continuation for protected detachment.
        /// Replaces the returned immediate child without inspecting or traversing parameter entries.
        /// </summary>
        /// <example>At declaration level 1, max_line_length = 30 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(int first, int second)
        ///     { }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M(
        ///         int first,
        ///         int second
        ///     )
        ///     { }
        /// }
        /// </code></example>
        private (MethodDeclarationSyntax Node, bool Changed) ReformatParameters(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken preceding = node.TypeParameterList?.GetLastToken() ?? node.Identifier;
            SyntaxToken attachedStart = node.TypeParameterList?.GetFirstToken() ?? node.Identifier;

            bool continued =
                !node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(attachedStart.Span, node.SyntaxTree, cancellationToken);

            bool detached =
                !preceding.Span.ConnectsOnTheSameLineWith(node.ParameterList.Span, node.SyntaxTree, cancellationToken);

            (ParameterListSyntax parameters, bool changed) =
                node.ParameterList.Reformat(
                    options,
                    indentCount + (continued || detached ? 1u : 0u),
                    newLine,
                    cancellationToken
                );

            return changed ? (node.WithParameterList(parameters), true) : (node, false);
        }

        /// <summary>Resolves clause starts one level beyond the current method-name component's baseline.</summary>
        /// <example>At declaration level 1, an inline name gives section level 2; a continued name gives level 3.</example>
        private uint GetSectionIndentCount(uint indentCount, CancellationToken cancellationToken)
        {
            SyntaxToken name = node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;

            return indentCount
                + (
                    node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(name.Span, node.SyntaxTree, cancellationToken)
                        ? 1u
                        : 2u
                );
        }

        /// <summary>Tests only the current line that moving this still-inline component can shorten.</summary>
        /// <example>An overlong name line returns true; an overlong constraint on a separate line does not.</example>
        private bool CanWrap(SyntaxToken first, FormattingOptions options, CancellationToken cancellationToken) =>
            first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
            && node.IsMaxLineLengthExceeded(options, first, cancellationToken);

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
                cancellationToken
            );

        /// <summary>
        /// Checks whether the actual source span from the first header token through the method terminator crosses lines.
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
        /// </code>
        /// </example>
        internal bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            TextSpan span = TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End);

            return span.IsMultiline(node.SyntaxTree, cancellationToken);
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
        /// Normalizes direct header-component boundaries and places constraint clauses as one section.
        /// Preserves component interiors and inline spacing; does not format parameter-list interiors or move the body.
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
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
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

            List<SyntaxNodeOrToken> components = [.. node.Modifiers, node.ReturnType];

            if (node.ExplicitInterfaceSpecifier is not null)
            {
                components.Add(node.ExplicitInterfaceSpecifier);
            }

            components.Add(node.Identifier);

            if (node.TypeParameterList is not null)
            {
                components.Add(node.TypeParameterList);
            }

            components.Add(node.ParameterList);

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

            if (node.ConstraintClauses.Count == 0)
            {
                return (node, changed);
            }

            // Normalize the preceding header first: introduced comment breaks also require expansion.
            // Every clause shares the name's continuation baseline; interiors remain delegated.
            SyntaxToken name = node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;
            bool continuedName =
                !node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(name.Span, node.SyntaxTree, cancellationToken);

            (newNode, bool constraintsChanged) =
                node.ReformatConstraintSection(
                    node.ConstraintClauses,
                    node.GetFirstHeaderToken(),
                    node.ParameterList,
                    indentCount + (continuedName ? 2u : 1u),
                    options,
                    newLine,
                    cancellationToken
                );

            return (newNode, changed || constraintsChanged);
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
        /// Places the immediate arrow-clause child and applies both exterior edges of the header/body boundary.
        /// The arrow/expression boundary remains with the existing clause operation.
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
}

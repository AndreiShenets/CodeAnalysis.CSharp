using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class OperatorDeclarationSyntaxExtensions
{
    extension(OperatorDeclarationSyntax node)
    {
        /// <summary>
        /// Formats operator-owned header, attribute, body-start and terminator boundaries, then applies header
        /// width reductions right to left: the operator component, the return type, and modifiers after the first.
        /// The operator component is <c>operator [checked] &lt;token&gt;</c>, with any explicit-interface specifier.
        /// A fitting prefix through a compact nonempty parameter opener leaves header placement unchanged
        /// for the parameter owner's independent chopping. Child interiors remain opaque.
        /// </summary>
        /// <example>At declaration level 1, with max_line_length = 30 and default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     public static string operator -(C x) =>
        ///         "An indivisible string longer than the configured limit";
        /// }
        /// // After:
        /// class C
        /// {
        ///     public static string
        ///         operator -(C x) =>
        ///         "An indivisible string longer than the configured limit";
        /// }
        /// ]]></code></example>
        internal (OperatorDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (OperatorDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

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

            bool componentChanged = false;

            if (result.CanWrap(result.GetComponentFirstToken(), options, indentCount, cancellationToken))
            {
                (result, componentChanged) =
                    result.ReformatComponentPlacement(options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            bool returnTypeChanged = false;

            if (result.Modifiers.Count > 0
                && result.CanWrap(result.ReturnType.GetFirstToken(), options, indentCount, cancellationToken)
            )
            {
                (result, returnTypeChanged) =
                    result.ReformatReturnTypePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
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
                if (!result.CanWrap(result.Modifiers[index], options, indentCount, cancellationToken))
                {
                    continue;
                }

                (result, _) =
                    result.ReformatModifierPlacement(index, options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
                modifiersChanged = true;
            }

            return (result, changed || componentChanged || returnTypeChanged || modifiersChanged);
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
        ///     public
        ///         void operator ++() {}
        /// }
        /// // After:
        /// class C
        /// {
        ///     public
        ///         void operator ++()
        ///     {}
        /// }
        /// ]]></code></example>
        private (OperatorDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (OperatorDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            bool terminatorChanged = false;

            if (result.Body is null)
            {
                (result, terminatorChanged) =
                    result.ReformatSemicolonBoundary(options, indentCount, newLine, cancellationToken);
            }

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            bool bodyChanged = false;

            if (result.Body is { } body)
            {
                bool separate =
                    result.HasMultilineHeaderOrBody(cancellationToken)
                    || result.IsMaxLineLengthExceeded(options, body.GetFirstToken(), cancellationToken);

                (result, bodyChanged) =
                    result.ReformatBoundaries(
                        [result.ParameterList, body],
                        BoundaryLayout.Structural(indentCount, separate),
                        options,
                        newLine,
                        cancellationToken
                    );
            }
            else if (result.ExpressionBody is { } expressionBody)
            {
                // An already separated expression belongs to the clause's interior layout.
                bool separate =
                    expressionBody.Span.IsSingleLine(result.SyntaxTree, cancellationToken)
                    && result.IsMaxLineLengthExceeded(options, expressionBody.GetFirstToken(), cancellationToken);

                (result, bodyChanged) =
                    result.ReformatBoundaries(
                        [result.ParameterList, expressionBody],
                        BoundaryLayout.Structural(indentCount + 1, separate),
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

        /// <summary>
        /// Joins the parameter opener across whitespace only, then normalizes direct header boundaries at one flat
        /// continuation level without shifting child interiors. A separated <c>operator</c> keyword after an
        /// explicit-interface specifier uses one level beyond the specifier's starting line. A multiline return
        /// type requires separation from the preceding modifier and the following operator component.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     public
        /// static C operator -
        ///         (C value) => value;
        /// }
        /// // After:
        /// class C
        /// {
        ///     public
        ///         static C operator -(C value) => value;
        /// }
        /// // Before and after (a comment protects the opener):
        /// class C
        /// {
        ///     public static C operator - // operand
        ///         (C value) => value;
        /// }
        /// ]]></code></example>
        private (OperatorDeclarationSyntax Node, bool Changed) ReformatHeader(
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

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.OperatorToken.JoinWhitespaceOnlyBoundary(node.ParameterList, default, cancellationToken);

            if (joined)
            {
                SyntaxToken operatorToken = node.OperatorToken;
                SyntaxToken opener = node.ParameterList.OpenParenToken;

                node =
                    node.ReplaceTokens(
                        [operatorToken, opener],
                        (original, _) =>
                            original == operatorToken
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

            List<SyntaxNodeOrToken> parts =
                [
                    .. node.Modifiers,
                    node.ReturnType,
                    node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.OperatorKeyword
                ];

            // A specifier's following operator component uses the specifier baseline instead.
            if (node.ExplicitInterfaceSpecifier is null)
            {
                parts.AddRange(node.GetComponentTail());
            }

            (OperatorDeclarationSyntax result, bool boundariesChanged) =
                node.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool specifierChanged = false;

            if (result.ExplicitInterfaceSpecifier is not null)
            {
                (result, specifierChanged) =
                    result.ReformatSpecifiedComponent(options, indentCount, newLine, cancellationToken);
            }

            bool returnTypeChanged = false;

            if (result.ReturnType.Span.IsMultiline(result.SyntaxTree, cancellationToken))
            {
                List<SyntaxNodeOrToken> separated = [];

                if (result.Modifiers.Count > 0)
                {
                    separated.Add(result.Modifiers[result.Modifiers.Count - 1]);
                }

                separated.Add(result.ReturnType);
                separated.Add(result.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? result.OperatorKeyword);

                (result, returnTypeChanged) =
                    result.ReformatBoundaries(
                        separated,
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            return (
                result,
                headerStartChanged
                    || joined
                    || boundariesChanged
                    || specifierChanged
                    || returnTypeChanged
            );
        }

        /// <summary>
        /// Normalizes the specifier/<c>operator</c> boundary at one level beyond the specifier's starting line,
        /// and the remaining operator-component boundaries at the ordinary header continuation.
        /// Preserves the specifier interior and its terminal dot.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C : I<C>
        /// {
        ///     static C
        ///         I<C>.
        ///     operator -(C value) => value;
        /// }
        /// // After:
        /// class C : I<C>
        /// {
        ///     static C
        ///         I<C>.
        ///             operator -(C value) => value;
        /// }
        /// ]]></code></example>
        private (OperatorDeclarationSyntax Node, bool Changed) ReformatSpecifiedComponent(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ExplicitInterfaceSpecifierSyntax specifier =
                node.ExplicitInterfaceSpecifier ?? throw new InvalidOperationException();

            // The specifier's starting line is the operator line or an ordinary continuation line.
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

            (OperatorDeclarationSyntax result, bool keywordChanged) =
                node.ReformatBoundaries(
                    [specifier, node.OperatorKeyword],
                    BoundaryLayout.Structural(indentCount: specifierIndentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            List<SyntaxNodeOrToken> componentParts = [result.OperatorKeyword, .. result.GetComponentTail()];

            (result, bool componentChanged) =
                result.ReformatBoundaries(
                    componentParts,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, keywordChanged || componentChanged);
        }

        /// <summary>
        /// Tests only the line that moving this still-inline part can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// </summary>
        /// <example>At declaration level 1, with max_line_length = 30 and default indentation:
        /// <code><![CDATA[
        /// // Input, first = operator keyword:
        /// class C
        /// {
        ///     public static C operator -(C first, C second) => first;
        /// }
        /// // Result: true; the line holding operator exceeds 30 at its structural level.
        /// // Input, first = operator keyword (already separated):
        /// class C
        /// {
        ///     public static C
        ///         operator -(C x) => x;
        /// }
        /// // Result: false; operator does not share a line with the preceding token.
        /// // Input, first = static modifier (excess authored indentation only):
        /// class C
        /// {
        ///                       public static C operator -(C x) => x;
        /// }
        /// // Result: false; at level 1 the line fits.
        /// ]]></code></example>
        private bool CanWrap(
            SyntaxToken first,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, first, cancellationToken)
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
        /// Returns the first modifier, or the first return-type token when there are no modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input operator: [System.Obsolete] public static C operator -(C x) => x;
        /// // Result: the public keyword token.
        /// // Input operator: C I<C>.operator -(C x) => x;
        /// // Result: the C identifier token.
        /// ]]></code>
        /// </example>
        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.ReturnType.GetFirstToken();

        /// <summary>
        /// Returns the first token of the operator component: the explicit-interface specifier, or <c>operator</c>.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input operator: public static C operator checked -(C x) => x;
        /// // Result: the operator keyword token.
        /// // Input operator: static C I<C>.operator -(C x) => x;
        /// // Result: the I identifier token.
        /// ]]></code>
        /// </example>
        private SyntaxToken GetComponentFirstToken() =>
            node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.OperatorKeyword;

        /// <summary>
        /// Returns the operator-component parts after <c>operator</c>: optional <c>checked</c>, the operator token
        /// and the attached parameter list.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input operator: public static C operator checked -(C x) => x;
        /// // Result: checked, -, (C x).
        /// // Input operator: public void operator ++() { }
        /// // Result: ++, ().
        /// ]]></code>
        /// </example>
        private List<SyntaxNodeOrToken> GetComponentTail()
        {
            List<SyntaxNodeOrToken> parts = [];

            if (node.CheckedKeyword.RawKind != 0)
            {
                parts.Add(node.CheckedKeyword);
            }

            parts.Add(node.OperatorToken);
            parts.Add(node.ParameterList);

            return parts;
        }

        /// <summary>
        /// Checks whether the actual source span from the first header token through the operator terminator crosses lines.
        /// Excludes attributes and trivia after the terminator; does not predict future child expansion.
        /// </summary>
        /// <example>
        /// <code>
        /// // true:
        /// class C
        /// {
        ///     public void operator ++()
        ///     { }
        /// }
        /// // false:
        /// class C
        /// {
        ///     public void operator ++() { }
        /// }
        /// </code>
        /// </example>
        private bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            TextSpan span = TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End);

            return span.IsMultiline(node.SyntaxTree, cancellationToken);
        }

        /// <summary>
        /// Breaks before the whole operator component at one level beyond the operator baseline.
        /// An explicit-interface specifier moves with it; return-type and parameter-list interiors remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static C operator -(C x) =&gt; x;
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public static C
        ///         operator -(C x) =&gt; x;
        /// }
        /// </code>
        /// </example>
        private (OperatorDeclarationSyntax Node, bool Changed) ReformatComponentPlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.ReturnType, node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.OperatorKeyword],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Breaks between the final modifier and the return type at header-continuation indentation.
        /// Callers apply it only when a modifier precedes the type.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static C operator -(C x) =&gt; x;
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public static
        ///         C operator -(C x) =&gt; x;
        /// }
        /// </code>
        /// </example>
        private (OperatorDeclarationSyntax Node, bool Changed) ReformatReturnTypePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Modifiers[node.Modifiers.Count - 1], node.ReturnType],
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
        /// With <c>index = 1</c>, four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static
        ///         C operator -(C x) =&gt; x;
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public
        ///         static
        ///         C operator -(C x) =&gt; x;
        /// }
        /// </code>
        /// </example>
        private (OperatorDeclarationSyntax Node, bool Changed) ReformatModifierPlacement(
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
        /// Normalizes the boundary from an expression body or a bodyless operator's parameter list to its semicolon.
        /// Places the semicolon below trailing multiline comments at the operator baseline; otherwise preserves authored placement.
        /// Preserves child interiors, code-attached comment interiors, and semicolon trailing trivia.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// interface I&lt;T&gt; where T : I&lt;T&gt;
        /// {
        ///     static abstract T operator -(T value)
        ///
        ///           ;
        /// }
        /// // After (Changed = true):
        /// interface I&lt;T&gt; where T : I&lt;T&gt;
        /// {
        ///     static abstract T operator -(T value)
        ///     ;
        /// }
        /// </code>
        /// </example>
        private (OperatorDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken precedingToken =
                node.ExpressionBody?.GetLastToken() ?? node.ParameterList.GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                precedingToken.ReformatBoundaryTrivia(
                    node.SemicolonToken,
                    // A standalone terminator closes the operator at its header baseline.
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // Both edges belong to the operator. Only the preceding child's exterior trivia is replaced;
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
}

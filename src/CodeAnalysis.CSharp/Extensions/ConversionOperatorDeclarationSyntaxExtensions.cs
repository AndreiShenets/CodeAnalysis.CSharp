using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConversionOperatorDeclarationSyntaxExtensions
{
    extension(ConversionOperatorDeclarationSyntax node)
    {
        /// <summary>
        /// Formats conversion-owned header, attribute, body-start and terminator boundaries, then moves header parts
        /// right to left for width, one part per step: the type with its attached parameter list, <c>checked</c>,
        /// <c>operator</c>, any explicit-interface specifier, <c>implicit</c>/<c>explicit</c>, and modifiers after
        /// the first. A fitting prefix through a compact nonempty parameter opener leaves header placement unchanged
        /// for the parameter owner's independent chopping. Child interiors remain opaque.
        /// </summary>
        /// <example>At declaration level 1 and max_line_length = 24 (the ruler marks column 24):
        /// <code><![CDATA[
        /// //                      ↓
        /// // Before:
        /// class C
        /// {
        ///     public static implicit operator int(C value) => 0;
        /// }
        /// // After (arrow, then int(…), operator and implicit move):
        /// class C
        /// {
        ///     public static
        ///         implicit
        ///         operator
        ///         int(C value)
        ///         => 0;
        /// }
        /// ]]></code></example>
        internal (ConversionOperatorDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            uint parameterListIndentCount = indentationWalker.GetIndentCount(node.ParameterList);
            // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
            // keeps the header together, and width reductions stay with the header's own steps.
            bool typeStaysMultiline =
                node.Type.StaysMultiline(
                    options.WithoutLineLimit(),
                    indentationWalker,
                    cancellationToken
                );
            HeaderPrediction prediction =
                node.PredictHeader(node.GetFirstHeaderToken(), options, indentationWalker, cancellationToken);

            // A type whose only breaks its owners will join is measured on its joined line.
            bool typeJoins = node.Type.WillJoinToOneLine(options, indentationWalker, cancellationToken);

            (ConversionOperatorDeclarationSyntax result, bool changed) =
                node.ReformatStructure(
                    options,
                    indentCount,
                    typeStaysMultiline,
                    typeJoins,
                    prediction,
                    parameterListIndentCount,
                    newLine,
                    cancellationToken
                );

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

            (result, bool headerChanged) =
                result.ReformatHeaderPartsForWidth(
                    current => current.GetHeaderParts(),
                    // Moved header parts move the parameter list's line, so the arrow follows its new baseline.
                    current =>
                        current.ReformatStructure(
                                options,
                                indentCount,
                                typeStaysMultiline,
                                typeJoins,
                                prediction,
                                current.GetMovedListIndentCount(
                                    current.GetFirstHeaderToken(),
                                    current.ParameterList.OpenParenToken,
                                    indentCount,
                                    parameterListIndentCount,
                                    cancellationToken
                                ),
                                newLine,
                                cancellationToken
                            )
                            .Node,
                    indentCount,
                    options,
                    newLine,
                    cancellationToken,
                    current => typeJoins ? current.Type : null
                );

            return (result, changed || headerChanged);
        }

        /// <summary>
        /// Establishes owned starts and terminators before measuring width, preserving child interiors.
        /// Places the whole block or arrow clause without formatting its interior; attributes are reconciled
        /// after actual body placement makes the declaration multiline. A compact arrow clause moves intact
        /// when its current line exceeds the limit; an already separated expression keeps its clause placement.
        /// When <paramref name="typeJoins"/>, the body line is measured with the type joined.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     public
        ///         static implicit operator int(C x) {
        ///         return 0;
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     public
        ///         static implicit operator int(C x)
        ///     {
        ///         return 0;
        ///     }
        /// }
        /// ]]></code></example>
        private (ConversionOperatorDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
            bool typeJoins,
            HeaderPrediction prediction,
            uint parameterListIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ConversionOperatorDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, typeStaysMultiline, newLine, cancellationToken);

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
                    prediction.HeaderPartStaysMultiline
                    || result.HasBreakBetweenDirectParts(
                        result.GetFirstHeaderToken(),
                        body.GetLastToken(),
                        cancellationToken
                    )
                    || result.IsBodyLineExceeded(body.GetFirstToken(), typeJoins, options, cancellationToken);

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
                // After a multiline signature, a compact clause continues the line where the parameter list starts.
                bool multilineSignature =
                    prediction.SignatureStaysMultiline && result.HasMultilineSignature(cancellationToken);

                bool separate =
                    expressionBody.Span.IsSingleLine(result.SyntaxTree, cancellationToken)
                    && (
                        multilineSignature
                        || result.IsBodyLineExceeded(expressionBody.GetFirstToken(), typeJoins, options, cancellationToken)
                    );

                (result, bodyChanged) =
                    result.ReformatBoundaries(
                        [result.ParameterList, expressionBody],
                        BoundaryLayout.Structural((multilineSignature ? parameterListIndentCount : indentCount) + 1, separate),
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
        /// Joins the parameter opener to the type across whitespace only, then normalizes direct header boundaries at
        /// one flat continuation level without shifting child interiors. A separated <c>operator</c> keyword after an
        /// explicit-interface specifier uses one level beyond the specifier's starting line. A type that stays
        /// multiline (<paramref name="typeStaysMultiline"/>, read on the original declaration) moves alone to the
        /// continuation, leaving <c>operator</c> and any <c>checked</c> on the preceding line.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     public static implicit operator System.Collections.Generic.List<
        ///             C
        ///         >(C value) => null;
        /// }
        /// // After:
        /// class C
        /// {
        ///     public static implicit operator
        ///         System.Collections.Generic.List<
        ///             C
        ///         >(C value) => null;
        /// }
        /// // Before and after (a comment protects the opener):
        /// class C
        /// {
        ///     public static implicit operator int // operand
        ///         (C value) => 0;
        /// }
        /// ]]></code></example>
        private (ConversionOperatorDeclarationSyntax Node, bool Changed) ReformatHeader(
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

            SyntaxToken typeLast = node.Type.GetLastToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                typeLast.JoinWhitespaceOnlyBoundary(node.ParameterList, default, cancellationToken);

            if (joined)
            {
                SyntaxToken opener = node.ParameterList.OpenParenToken;

                node =
                    node.ReplaceTokens(
                        [typeLast, opener],
                        (original, _) =>
                            original == typeLast
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

            List<SyntaxNodeOrToken> parts =
                [
                    .. node.Modifiers,
                    node.ImplicitOrExplicitKeyword,
                    node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.OperatorKeyword
                ];

            // A specifier's following operator component uses the specifier baseline instead.
            if (node.ExplicitInterfaceSpecifier is null)
            {
                parts.AddRange(node.GetComponentTail());
            }

            (ConversionOperatorDeclarationSyntax result, bool boundariesChanged) =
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

            bool typeChanged = false;

            if (typeStaysMultiline && result.Type.Span.IsMultiline(result.SyntaxTree, cancellationToken))
            {
                SyntaxToken preceding =
                    result.CheckedKeyword.RawKind != 0
                        ? result.CheckedKeyword
                        : result.OperatorKeyword;

                (result, typeChanged) =
                    result.ReformatBoundaries(
                        [preceding, result.Type],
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
                    || typeChanged
            );
        }

        /// <summary>
        /// Normalizes the specifier/<c>operator</c> boundary at one level beyond the specifier's starting line,
        /// and the remaining conversion-component boundaries at the ordinary header continuation.
        /// Preserves the specifier interior and its terminal dot.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C : I<C>
        /// {
        ///     static implicit
        ///         I<C>.
        ///     operator int(C value) => 0;
        /// }
        /// // After:
        /// class C : I<C>
        /// {
        ///     static implicit
        ///         I<C>.
        ///             operator int(C value) => 0;
        /// }
        /// ]]></code></example>
        private (ConversionOperatorDeclarationSyntax Node, bool Changed) ReformatSpecifiedComponent(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ExplicitInterfaceSpecifierSyntax specifier =
                node.ExplicitInterfaceSpecifier ?? throw new InvalidOperationException();

            // The specifier's starting line is the conversion line or an ordinary continuation line.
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

            (ConversionOperatorDeclarationSyntax result, bool keywordChanged) =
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
        /// Returns the first modifier, or <c>implicit</c>/<c>explicit</c> when there are no modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input conversion: [System.Obsolete] public static implicit operator int(C x) => 0;
        /// // Result: the public keyword token.
        /// ]]></code>
        /// </example>
        /// <summary>
        /// Tests the line holding the body start; a type whose breaks will join is measured as joined when it shares
        /// that line.
        /// </summary>
        /// <example>At max_line_length = 40:
        /// <code><![CDATA[
        ///     public static implicit operator int
        ///         [](C c) => [];
        /// // Body start =>, typeJoins = true: measures "    public static implicit operator int[](C c) => [];"
        /// // (51 columns): true.
        /// ]]></code></example>
        private bool IsBodyLineExceeded(
            SyntaxToken bodyStart,
            bool typeJoins,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            (typeJoins ? node.IsJoinedPartLineExceeded(options, bodyStart, node.Type, cancellationToken) : null)
            ?? node.IsMaxLineLengthExceeded(options, bodyStart, cancellationToken);

        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.ImplicitOrExplicitKeyword;

        /// <summary>
        /// Returns the header parts in source order for width movement: modifiers, <c>implicit</c>/<c>explicit</c>,
        /// any explicit-interface specifier, <c>operator</c>, optional <c>checked</c>, and the type.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input conversion: public static explicit operator checked int(C x) => 0;
        /// // Result: public, static, explicit, operator, checked, int.
        /// // Input conversion: static implicit I<C>.operator int(C x) => 0;
        /// // Result: static, implicit, I<C>., operator, int.
        /// ]]></code>
        /// </example>
        private List<SyntaxNodeOrToken> GetHeaderParts()
        {
            List<SyntaxNodeOrToken> parts = [.. node.Modifiers, node.ImplicitOrExplicitKeyword];

            if (node.ExplicitInterfaceSpecifier is { } specifier)
            {
                parts.Add(specifier);
            }

            parts.Add(node.OperatorKeyword);

            if (node.CheckedKeyword.RawKind != 0)
            {
                parts.Add(node.CheckedKeyword);
            }

            parts.Add(node.Type);

            return parts;
        }

        /// <summary>
        /// Returns the conversion-component parts after <c>operator</c>: optional <c>checked</c>, the type and the
        /// attached parameter list.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input conversion: public static explicit operator checked int(C x) => 0;
        /// // Result: checked, int, (C x).
        /// // Input conversion: public static implicit operator int(C x) => 0;
        /// // Result: int, (C x).
        /// ]]></code>
        /// </example>
        private List<SyntaxNodeOrToken> GetComponentTail()
        {
            List<SyntaxNodeOrToken> parts = [];

            if (node.CheckedKeyword.RawKind != 0)
            {
                parts.Add(node.CheckedKeyword);
            }

            parts.Add(node.Type);
            parts.Add(node.ParameterList);

            return parts;
        }

        /// <summary>
        /// Normalizes the boundary from an expression body or a bodyless conversion's parameter list to its semicolon.
        /// Places the semicolon below trailing multiline comments at the conversion baseline; otherwise preserves
        /// authored placement. Preserves child interiors, code-attached comment interiors, and semicolon trailing trivia.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<T> where T : I<T>
        /// {
        ///     static abstract implicit operator int(T value)
        ///
        ///           ;
        /// }
        /// // After (Changed = true):
        /// interface I<T> where T : I<T>
        /// {
        ///     static abstract implicit operator int(T value)
        ///     ;
        /// }
        /// ]]></code>
        /// </example>
        private (ConversionOperatorDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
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
                    // A standalone terminator closes the conversion at its header baseline.
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // Both edges belong to the conversion. Only the preceding child's exterior trivia is replaced;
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

    extension(ConversionOperatorDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this conversion operator declaration's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  public  static  implicit  operator  int (C x)  => 0 ;
        /// // After:
        /// [A][B(false)] public static implicit operator int(C x) => 0;
        /// ]]></code></example>
        internal (ConversionOperatorDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this conversion operator declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ImplicitOrExplicitKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OperatorKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.None,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when left.Is(node.CheckedKeyword) => InlineSeparator.Space,
                _ when left.Is(node.ExplicitInterfaceSpecifier) => InlineSeparator.None,
                _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.Is(node.Body) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}

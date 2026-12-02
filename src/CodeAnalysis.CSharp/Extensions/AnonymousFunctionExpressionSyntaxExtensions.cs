using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>
/// Describes one anonymous-function class's direct header parts for the shared layout operations.
/// Each delegate reads only the function's own direct children.
/// </summary>
/// <param name="GetHeader">Modifiers and the following header parts in source order, excluding attributes and body.</param>
/// <param name="GetNameComponent">The parameter list or parameter that ends the header, or null without one.</param>
/// <param name="GetWidthParts">Header parts that may move for width, in source order.</param>
/// <param name="GetJoinedOpener">A parameter opener that joins its preceding header token, or default.</param>
/// <param name="GetParameterList">The list whose own chopping may resolve header width, or null.</param>
/// <param name="GetReturnType">The explicit return type, or null.</param>
internal sealed record AnonymousFunctionShape<TNode>(
    Func<TNode, IReadOnlyList<SyntaxNodeOrToken>> GetHeader,
    Func<TNode, SyntaxNodeOrToken?> GetNameComponent,
    Func<TNode, IReadOnlyList<SyntaxNodeOrToken>> GetWidthParts,
    Func<TNode, SyntaxToken> GetJoinedOpener,
    Func<TNode, ParameterListSyntax?> GetParameterList,
    Func<TNode, TypeSyntax?> GetReturnType
)
    where TNode : AnonymousFunctionExpressionSyntax;

internal static class AnonymousFunctionExpressionSyntaxExtensions
{
    extension<TNode>(TNode node) where TNode : AnonymousFunctionExpressionSyntax
    {
        /// <summary>
        /// Formats an anonymous function's owned header, attribute, arrow and body boundaries at its structural
        /// baseline B, then applies the header width order: move the arrow or compact block body, leave a list whose
        /// own chopping fits, otherwise move header parts right to left. The parent places the whole function;
        /// child interiors (parameter list entries, return type, body contents) stay with their owners.
        /// </summary>
        /// <remarks>
        /// Separated header parts use B + 1. A leading arrow uses one level beyond the line where the parameter list
        /// or parameter starts; a block body starts its own line at B when the function is or will become multiline.
        /// Width is measured on the full containing line in the available parent context.
        /// The result reports a change only when its trivia differs from the input, so a join that a width move
        /// undoes again in the same pass leaves the function unchanged.
        /// </remarks>
        /// <example>At B = 3 with max_line_length = 20:
        /// <code><![CDATA[
        /// // Before:
        ///             static int () => 0;
        /// // After (arrow moves, the empty list cannot chop, so the list moves):
        ///             static int
        ///                 ()
        ///                     => 0;
        /// ]]></code></example>
        internal (TNode Node, bool Changed) ReformatFunctionLayout(
            AnonymousFunctionShape<TNode> shape,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            TNode result =
                node.ReformatFunctionStructure(
                    node,
                    shape,
                    join: true,
                    indentCount,
                    options,
                    indentationWalker,
                    newLine,
                    cancellationToken
                );

            // Measured in context: the line holding the opener may start before the function, as after return.
            TNode contextual = (TNode)indentationWalker.GetInContext(node, result);

            // A list that will be multiline chops as a child, so its line ends at the opener.
            if (shape.GetParameterList(result) is { } list
                && shape.GetParameterList(contextual) is { } contextualList
                && contextualList.FitsAfterParameterChopping(
                    contextual.AncestorsAndSelf().Last(),
                    contextualList.OpenParenToken,
                    options,
                    result.GetHeaderLineIndentCount(shape, list.OpenParenToken, indentCount, cancellationToken),
                    cancellationToken,
                    shape.GetParameterList(node)?.WillBeMultiline(options, indentationWalker, cancellationToken) == true
                )
            )
            {
                return (result, !result.HasSameTrivia(node));
            }

            for (int index = shape.GetWidthParts(result).Count - 1; index > 0; index--)
            {
                IReadOnlyList<SyntaxNodeOrToken> parts = shape.GetWidthParts(result);
                SyntaxNodeOrToken part = parts[index];
                SyntaxToken first = part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();

                // A part that is or will be multiline moves even after a narrow left part, so its continuation lines
                // align with its start. The prediction reads the registered part at the same position.
                bool multiline =
                    part.IsNode
                    && (
                        part.AsNode()!.Span.IsMultiline(result.SyntaxTree, cancellationToken)
                        || (
                            shape.GetWidthParts(node)[index].AsNode() is { } originalPart
                            && originalPart.WillBeMultiline(options, indentationWalker, cancellationToken)
                        )
                    );

                if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, result.SyntaxTree, cancellationToken)
                    || !indentationWalker.IsMaxLineLengthExceeded(node, result, first, options)
                    || (!multiline && indentationWalker.FollowsNarrowLeftPart(node, result, first, options))
                )
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [parts[index - 1], part],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                result =
                    result.ReformatFunctionStructure(
                        node,
                        shape,
                        join: false,
                        indentCount,
                        options,
                        indentationWalker,
                        newLine,
                        cancellationToken
                    );
            }

            return (result, !result.HasSameTrivia(node));
        }

        /// <summary>
        /// Predicts whether this function will be multiline after its own layout and its children's predicted
        /// layout, at its current position: a direct child will be multiline, or a break remains between its direct
        /// parts after its own layout. A break inside a child that the child's owner will join does not count.
        /// Read-only: computes the function's own layout without registering it, and asks only its direct children
        /// through the shared prediction dispatcher.
        /// </summary>
        /// <example><code><![CDATA[
        /// // true: the block body will expand
        /// () => { return 0; }
        /// // false: the operand break joins
        /// x => !
        ///     x
        /// // false at default width:
        /// () => 0
        /// ]]></code></example>
        internal bool WillFunctionBeMultiline(
            AnonymousFunctionShape<TNode> shape,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.ChildNodes().Any(child => child.WillBeMultiline(options, indentationWalker, cancellationToken))
            || node.ReformatFunctionLayout(shape, options, indentationWalker, SyntaxFactory.LineFeed, cancellationToken)
                .Node
                .HasBreakBetweenDirectParts(cancellationToken);

        /// <summary>
        /// Establishes owned header, attribute, arrow and body boundaries for one pass of the function layout.
        /// Joins a whitespace-only break before the parameter opener only when <paramref name="join"/> is set.
        /// Width decisions measure <paramref name="original"/>'s parent context around the current candidate.
        /// </summary>
        private TNode ReformatFunctionStructure(
            TNode original,
            AnonymousFunctionShape<TNode> shape,
            bool join,
            uint indentCount,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            TNode result = node;
            // Read on the original function: a return type whose only breaks its owners will join keeps the header
            // together.
            bool multilineReturnType =
                shape.GetReturnType(original).ReturnTypeStaysMultiline(options, indentationWalker, cancellationToken)
                && shape.GetReturnType(result).IsMultilineReturnType(cancellationToken);

            if (join && !multilineReturnType)
            {
                result = result.JoinParameterOpener(shape.GetJoinedOpener(result), cancellationToken);
            }

            (result, _) =
                result.ReformatBoundaries(
                    shape.GetHeader(result),
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            result =
                multilineReturnType
                    ? result.ReformatMultilineReturnType(shape, indentCount, options, newLine, cancellationToken)
                    : result;
            result = result.ReformatFunctionAttributes(original, indentCount, options, indentationWalker, newLine, cancellationToken);
            result = result.ReformatFunctionBody(original, shape, indentCount, options, indentationWalker, newLine, cancellationToken);

            return result.ReformatFunctionAttributes(original, indentCount, options, indentationWalker, newLine, cancellationToken);
        }

        /// <summary>
        /// Joins a whitespace-only break before the parameter opener with one space; comments keep the break.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// delegate
        ///     (int x) { }
        /// // After:
        /// delegate (int x) { }
        /// ]]></code></example>
        private TNode JoinParameterOpener(SyntaxToken opener, CancellationToken cancellationToken)
        {
            if (opener.RawKind == 0)
            {
                return node;
            }

            SyntaxToken preceding = opener.GetPreviousToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                preceding.JoinWhitespaceOnlyBoundary(
                    opener,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return joined
                ? node.ReplaceTokens(
                    [preceding, opener],
                    (originalToken, _) =>
                        originalToken == preceding
                            ? originalToken.WithTrailingTrivia(trailing)
                            : originalToken.WithLeadingTrivia(leading)
                )
                : node;
        }

        /// <summary>
        /// Separates a multiline return type from the preceding modifier at B + 1 and from the following parameter
        /// list, which starts at the type's own level. The type interior is unchanged. The caller applies it only
        /// to a return type that stays multiline after its own formatting.
        /// </summary>
        /// <example>At B = 0:
        /// <code><![CDATA[
        /// // Before:
        /// static Dictionary<
        ///         string,
        ///         int
        ///     > () => null
        /// // After:
        /// static
        ///     Dictionary<
        ///         string,
        ///         int
        ///     >
        ///     ()
        ///         => null
        /// ]]></code></example>
        private TNode ReformatMultilineReturnType(
            AnonymousFunctionShape<TNode> shape,
            uint indentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!shape.GetReturnType(node).IsMultilineReturnType(cancellationToken)
                || shape.GetNameComponent(node) is null
            )
            {
                return node;
            }

            TNode result = node;

            if (result.Modifiers.Count > 0)
            {
                (result, _) =
                    result.ReformatBoundaries(
                        [result.Modifiers.Last(), shape.GetReturnType(result)!],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            uint typeIndentCount = indentCount + (result.Modifiers.Count > 0 ? 1u : 0u);

            (result, _) =
                result.ReformatBoundaries(
                    [shape.GetReturnType(result)!, shape.GetNameComponent(result)!.Value],
                    BoundaryLayout.Structural(typeIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            return result;
        }

        /// <summary>
        /// Places an attribute sequence at B and splits it when it is physically multiline, the function is
        /// multiline after the attributes, or the line holding the first opener exceeds width in parent context.
        /// List interiors stay with their owners.
        /// </summary>
        private TNode ReformatFunctionAttributes(
            TNode original,
            uint indentCount,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxList<AttributeListSyntax> lists = node.GetAttributeLists();

            if (lists.Count == 0)
            {
                return node;
            }

            bool hostMultiline =
                TextSpan.FromBounds(lists.Last().CloseBracketToken.GetNextToken().SpanStart, node.Span.End)
                    .IsMultilineAfterEmptyJoin(
                        (node as ParenthesizedLambdaExpressionSyntax)?.ParameterList,
                        node.SyntaxTree,
                        cancellationToken
                    );

            bool split =
                hostMultiline
                || indentationWalker.IsMaxLineLengthExceeded(original, node, lists[0].OpenBracketToken, options);

            return node.NormalizeAttributeSequence(options, indentCount, newLine, cancellationToken, split).Node;
        }

        /// <summary>
        /// Places the arrow and body. A compact expression body moves intact to a leading arrow after a multiline
        /// signature or when its line exceeds width, unless the code before the arrow is a narrow left part.
        /// A leading arrow joins a whitespace-only break before its expression; after a trailing arrow, a separated
        /// or multiline expression uses B + 1. A block body starts its own line at B (or at a leading arrow's level)
        /// when the function is or will become multiline, or its compact line exceeds width.
        /// </summary>
        /// <example>At B = 0:
        /// <code><![CDATA[
        /// // Before:
        /// (int value) => {
        ///     return value;
        /// }
        /// // After:
        /// (int value) =>
        /// {
        ///     return value;
        /// }
        /// ]]></code></example>
        private TNode ReformatFunctionBody(
            TNode original,
            AnonymousFunctionShape<TNode> shape,
            uint indentCount,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            TNode result = node;
            SyntaxNodeOrToken? nameComponent = shape.GetNameComponent(result);

            uint arrowIndentCount =
                nameComponent is { } name
                    ? result.GetHeaderLineIndentCount(
                        shape,
                        name.IsNode ? name.AsNode()!.GetFirstToken() : name.AsToken(),
                        indentCount,
                        cancellationToken
                    )
                    + 1
                    : indentCount + 1;

            if (result is LambdaExpressionSyntax lambda && nameComponent is { } arrowPredecessor)
            {
                SyntaxToken arrow = lambda.ArrowToken;

                bool arrowLeading =
                    !arrow.GetPreviousToken().Span.ConnectsOnTheSameLineWith(arrow.Span, result.SyntaxTree, cancellationToken);

                if (lambda.ExpressionBody is { } expression)
                {
                    bool singleLineExpression = expression.Span.IsSingleLine(result.SyntaxTree, cancellationToken);

                    // A body that spans lines only through breaks its owners will join still counts as compact and
                    // measures its line as joined.
                    bool compact =
                        arrow.Span.ConnectsOnTheSameLineWith(expression.GetFirstToken().Span, result.SyntaxTree, cancellationToken)
                        && (
                            singleLineExpression
                            || (
                                original is LambdaExpressionSyntax { ExpressionBody: { } originalBody }
                                && !originalBody.WillBeMultiline(
                                    options.WithoutLineLimit(),
                                    indentationWalker,
                                    cancellationToken
                                )
                            )
                        );

                    bool lineExceeded =
                        singleLineExpression
                            ? indentationWalker.IsMaxLineLengthExceeded(original, result, arrow, options)
                            : indentationWalker.IsJoinedMaxLineLengthExceeded(
                                original,
                                result,
                                arrow,
                                expression.GetLastToken(),
                                options
                            );

                    bool moveArrow =
                        !arrowLeading
                        && compact
                        && (
                            (
                                original.SignatureStaysMultiline(options, indentationWalker, cancellationToken)
                                && result.HasMultilineSignature(cancellationToken)
                            )
                            || (
                                lineExceeded
                                && !indentationWalker.FollowsNarrowLeftPart(original, result, arrow, options)
                            )
                        );

                    (result, _) =
                        result.ReformatBoundaries(
                            [arrowPredecessor, arrow],
                            BoundaryLayout.Structural(arrowIndentCount, moveArrow),
                            options,
                            newLine,
                            cancellationToken
                        );

                    if (arrowLeading || moveArrow)
                    {
                        result = result.JoinArrowExpression(cancellationToken);
                        LambdaExpressionSyntax joined = (LambdaExpressionSyntax)(SyntaxNode)result;

                        (result, _) =
                            result.ReformatBoundaries(
                                [joined.ArrowToken, joined.ExpressionBody!],
                                BoundaryLayout.Structural(arrowIndentCount + 1, breakRequired: false),
                                options,
                                newLine,
                                cancellationToken
                            );

                        return result;
                    }

                    LambdaExpressionSyntax current = (LambdaExpressionSyntax)(SyntaxNode)result;

                    bool expressionBreak =
                        current.ArrowToken.Span.ConnectsOnTheSameLineWith(
                            current.ExpressionBody!.GetFirstToken().Span,
                            result.SyntaxTree,
                            cancellationToken
                        )
                        // A break inside the body that its owner will join does not count.
                        && (
                            original is LambdaExpressionSyntax { ExpressionBody: { } originalExpression }
                                ? originalExpression.WillBeMultiline(options, indentationWalker, cancellationToken)
                                : current.ExpressionBody.Span.IsMultiline(result.SyntaxTree, cancellationToken)
                        );

                    (result, _) =
                        result.ReformatBoundaries(
                            [current.ArrowToken, current.ExpressionBody],
                            BoundaryLayout.Structural(indentCount + 1, expressionBreak),
                            options,
                            newLine,
                            cancellationToken
                        );

                    return result;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [arrowPredecessor, arrow],
                        BoundaryLayout.Structural(arrowIndentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                LambdaExpressionSyntax placed = (LambdaExpressionSyntax)(SyntaxNode)result;

                (result, _) =
                    result.ReformatBoundaries(
                        [placed.ArrowToken, placed.Block!],
                        BoundaryLayout.Structural(
                            arrowLeading ? arrowIndentCount : indentCount,
                            arrowLeading || result.RequiresSeparatedBlock(original, shape, options, indentationWalker, cancellationToken)
                        ),
                        options,
                        newLine,
                        cancellationToken
                    );

                return result;
            }

            if (result.Block is not { } block)
            {
                return result;
            }

            IReadOnlyList<SyntaxNodeOrToken> header = shape.GetHeader(result);

            (result, _) =
                result.ReformatBoundaries(
                    [header[header.Count - 1], block],
                    BoundaryLayout.Structural(
                        indentCount,
                        result.RequiresSeparatedBlock(original, shape, options, indentationWalker, cancellationToken)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            return result;
        }

        /// <summary>
        /// Tests whether a block body must start its own line: the function from its first header token is multiline,
        /// the block will become multiline, or the line holding a compact block opener exceeds width.
        /// </summary>
        private bool RequiresSeparatedBlock(
            TNode original,
            AnonymousFunctionShape<TNode> shape,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            BlockSyntax block = node.Block!;
            SyntaxNodeOrToken firstHeader = shape.GetHeader(node)[0];
            int start = firstHeader.IsNode ? firstHeader.AsNode()!.SpanStart : firstHeader.AsToken().SpanStart;

            return TextSpan.FromBounds(start, node.Span.End)
                    .IsMultilineAfterEmptyJoin(shape.GetParameterList(node), node.SyntaxTree, cancellationToken)
                || (original.Block is { } originalBlock && originalBlock.WillBeMultiline(options, indentationWalker, cancellationToken))
                || indentationWalker.IsMaxLineLengthExceeded(original, node, block.OpenBraceToken, options);
        }

        /// <summary>Joins a whitespace-only break between a leading arrow and its expression with one space.</summary>
        private TNode JoinArrowExpression(CancellationToken cancellationToken)
        {
            LambdaExpressionSyntax lambda = (LambdaExpressionSyntax)(SyntaxNode)node;
            SyntaxToken arrow = lambda.ArrowToken;
            SyntaxToken first = lambda.ExpressionBody!.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                arrow.JoinWhitespaceOnlyBoundary(first, SyntaxFactory.TriviaList(SyntaxFactory.Space), cancellationToken);

            return joined
                ? node.ReplaceTokens(
                    [arrow, first],
                    (originalToken, _) =>
                        originalToken == arrow
                            ? originalToken.WithTrailingTrivia(trailing)
                            : originalToken.WithLeadingTrivia(leading)
                )
                : node;
        }

        /// <summary>
        /// Returns the structural level of the header line holding a token: B on the first header line, the return
        /// type's own level for a list separated from a multiline return type, and B + 1 on other continuations.
        /// </summary>
        /// <example>At B = 0, the list of <c>static int</c> / <c>()</c> is at level 1; in <c>(int x)</c>, level 0.</example>
        private uint GetHeaderLineIndentCount(
            AnonymousFunctionShape<TNode> shape,
            SyntaxToken token,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            SyntaxNodeOrToken firstHeader = shape.GetHeader(node)[0];
            SyntaxToken firstToken = firstHeader.IsNode ? firstHeader.AsNode()!.GetFirstToken() : firstHeader.AsToken();

            if (firstToken.Span.ConnectsOnTheSameLineWith(token.Span, node.SyntaxTree, cancellationToken))
            {
                return indentCount;
            }

            return shape.GetReturnType(node) is { } returnType
                && returnType.GetFirstToken() == firstToken
                && returnType.IsMultilineReturnType(cancellationToken)
                    ? indentCount
                    : indentCount + 1;
        }
    }

    extension(TypeSyntax? returnType)
    {
        /// <summary>
        /// Tests whether a return type spans several lines. A ref type counts only through its underlying type,
        /// so authored ref/readonly keyword breaks keep their own host-relative layout.
        /// </summary>
        /// <example><c>ref</c> / <c>readonly int</c> returns false; <c>List&lt;</c> / <c>int</c> / <c>&gt;</c> returns true.</example>
        internal bool IsMultilineReturnType(CancellationToken cancellationToken) =>
            (returnType is RefTypeSyntax refType ? refType.Type : returnType) is { } type
            && type.Span.IsMultiline(type.SyntaxTree, cancellationToken);

        /// <summary>
        /// Predicts, without a maximum width, whether a return type stays multiline after its own formatting,
        /// counting a ref type only through its underlying type as <see cref="IsMultilineReturnType"/> does. Call on
        /// the original return type; read-only.
        /// </summary>
        /// <example><c>int</c> / <c>[]</c> returns false: the rank break joins. <c>List&lt;</c> / <c>int</c> /
        /// <c>&gt;</c> returns true.</example>
        internal bool ReturnTypeStaysMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            (returnType is RefTypeSyntax refType ? refType.Type : returnType) is { } type
            && type.StaysMultiline(
                options.WithoutLineLimit(),
                indentationWalker,
                cancellationToken
            );
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Tests whether two snapshots of the same syntax have identical tokens and trivia, token by token.
        /// Reads kinds, token text and trivia; tokens are expected to correspond one to one.
        /// </summary>
        /// <example>A rejoined and re-separated <c>(</c> with the same indentation compares equal.</example>
        internal bool HasSameTrivia(SyntaxNode other)
        {
            using IEnumerator<SyntaxToken> left = node.DescendantTokens().GetEnumerator();
            using IEnumerator<SyntaxToken> right = other.DescendantTokens().GetEnumerator();

            while (true)
            {
                bool leftMoved = left.MoveNext();
                bool rightMoved = right.MoveNext();

                if (leftMoved != rightMoved)
                {
                    return false;
                }

                if (!leftMoved)
                {
                    return SameTrivia(node.GetLeadingTrivia(), other.GetLeadingTrivia())
                        && SameTrivia(node.GetTrailingTrivia(), other.GetTrailingTrivia());
                }

                if (!left.Current.IsEquivalentTo(right.Current)
                    || !SameTrivia(left.Current.LeadingTrivia, right.Current.LeadingTrivia)
                    || !SameTrivia(left.Current.TrailingTrivia, right.Current.TrailingTrivia)
                )
                {
                    return false;
                }
            }

            static bool SameTrivia(SyntaxTriviaList first, SyntaxTriviaList second) =>
                first.Count == second.Count
                && first.Zip(second, static (a, b) => a.IsEquivalentTo(b)).All(static same => same);
        }
    }
}

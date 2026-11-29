using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConditionalExpressionSyntaxExtensions
{
    /// <summary>A conditional whose single-line text is longer than this chops.</summary>
    private const uint ChopTextLimit = 50;

    extension(ConditionalExpressionSyntax node)
    {
        /// <summary>
        /// Chops this conditional: <c>?</c> and <c>:</c> each lead their own line at the conditional's baseline + 1
        /// and join their branch. Only this conditional's condition/<c>?</c>/when-true/<c>:</c>/when-false
        /// boundaries change; branches and nested conditionals keep their interiors and chop through their own
        /// visits. Protective trivia keeps an operator trailing and its branch below it. See
        /// <see cref="WillChop"/> for the triggers.
        /// </summary>
        /// <example>At default options, with the conditional starting at baseline 3:
        /// <code>
        /// // Before:
        /// var size =
        ///     hasItems ?
        ///         items.Count :
        ///
        ///         0;
        /// var kind =
        ///     isA ? 1 : isB ? 2 : 0;
        /// var label = isEnabled ? "on" : "off";
        /// // After:
        /// var size =
        ///     hasItems
        ///         ? items.Count
        ///         : 0;
        /// var kind =
        ///     isA
        ///         ? 1
        ///         : isB
        ///             ? 2
        ///             : 0;
        /// var label = isEnabled ? "on" : "off";
        /// </code></example>
        internal (ConditionalExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.WillChop(options, indentationWalker, cancellationToken))
            {
                return (node, false);
            }

            uint operatorIndentCount = indentationWalker.GetIndentCount(node) + 1;

            (ConditionalExpressionSyntax result, bool joined, bool questionTrailing, bool colonTrailing) =
                node.JoinBranches(cancellationToken);

            bool changed = joined;

            (result, bool questionChanged) =
                result.ReformatOperator(
                    result.Condition,
                    result.QuestionToken,
                    questionTrailing,
                    operatorIndentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            changed |= questionChanged;

            (result, bool whenTrueChanged) =
                result.ReformatBoundaries(
                    [result.QuestionToken, result.WhenTrue],
                    BoundaryLayout.Structural(operatorIndentCount, questionTrailing),
                    options,
                    newLine,
                    cancellationToken
                );

            changed |= whenTrueChanged;

            (result, bool colonChanged) =
                result.ReformatOperator(
                    result.WhenTrue,
                    result.ColonToken,
                    colonTrailing,
                    operatorIndentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            changed |= colonChanged;

            (result, bool whenFalseChanged) =
                result.ReformatBoundaries(
                    [result.ColonToken, result.WhenFalse],
                    BoundaryLayout.Structural(operatorIndentCount, colonTrailing),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || whenFalseChanged);
        }

        /// <summary>
        /// Predicts whether this conditional will be multiline after formatting: it is multiline now or it chops.
        /// </summary>
        /// <example>
        /// <c>isA ? 1 : 2</c> at default width: false. <c>isA ? 1 : isB ? 2 : 0</c>: true, a nested conditional.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.WillChop(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tests the chop triggers: an authored break at an operator boundary, a branch that is a nested
        /// conditional (also inside parentheses), being such a nested conditional, a condition or branch that
        /// is or will be multiline, single-line text longer than fifty characters, or an overlong line.
        /// </summary>
        /// <example>
        /// <code>
        /// // false: short, no nested conditional
        /// isA ? 1 : 2
        /// // true: nested conditional branch, for both conditionals
        /// isA ? 1 : (isB ? 2 : 0)
        /// // true: a break before ':'
        /// isA ? 1
        ///     : 2
        /// </code></example>
        private bool WillChop(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasOperatorBoundaryBreak(cancellationToken)
            || IsConditional(node.WhenTrue)
            || IsConditional(node.WhenFalse)
            || node.IsNested(indentationWalker)
            || node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.WhenTrue.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.WhenFalse.WillBeMultiline(options, indentationWalker, cancellationToken)
            // Breaks that stay are caught by the other triggers, so the range measures as joined.
            || node.GetFirstToken().IsJoinedSyntaxWidthExceeded(
                node.GetLastToken(),
                ChopTextLimit,
                options.IndentSize,
                cancellationToken
            )
            || indentationWalker.IsMaxLineLengthExceeded(node, node, options);

        /// <summary>
        /// Tests whether a line break separates any of the four operator boundaries.
        /// </summary>
        /// <example>
        /// <c>isA ? 1 : 2</c>: false. <c>isA ? 1</c> followed by <c>: 2</c> on the next line: true.
        /// </example>
        private bool HasOperatorBoundaryBreak(CancellationToken cancellationToken) =>
            !node.IsInline(node.Condition.GetLastToken(), node.QuestionToken, cancellationToken)
            || !node.IsInline(node.QuestionToken, node.WhenTrue.GetFirstToken(), cancellationToken)
            || !node.IsInline(node.WhenTrue.GetLastToken(), node.ColonToken, cancellationToken)
            || !node.IsInline(node.ColonToken, node.WhenFalse.GetFirstToken(), cancellationToken);

        /// <summary>
        /// Joins a separated whitespace-only boundary after <c>?</c> or <c>:</c> to its branch with one space.
        /// Reports, per operator, whether protective trivia keeps it trailing: it shares a line with the part
        /// before it while its branch stays below.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// isA
        ///     ?
        ///     1
        ///     : // keep
        ///     2
        /// // After (questionTrailing = false, colonTrailing = false):
        /// isA
        ///     ? 1
        ///     : // keep
        ///     2
        /// </code>
        /// For <c>isA ? // keep</c> followed by <c>1 : 2</c>, <c>?</c> stays trailing (questionTrailing = true).
        /// </example>
        private (ConditionalExpressionSyntax Node, bool Changed, bool QuestionTrailing, bool ColonTrailing)
            JoinBranches(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            bool questionTrailing =
                node.JoinBranch(node.Condition, node.QuestionToken, node.WhenTrue, replacements, cancellationToken);

            bool colonTrailing =
                node.JoinBranch(node.WhenTrue, node.ColonToken, node.WhenFalse, replacements, cancellationToken);

            if (replacements.Count == 0)
            {
                return (node, false, questionTrailing, colonTrailing);
            }

            ConditionalExpressionSyntax result =
                node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]);

            return (result, true, questionTrailing, colonTrailing);
        }

        /// <summary>
        /// Joins one operator to its separated branch when the boundary is whitespace-only, recording both edited
        /// tokens as replacements; returns whether the operator stays trailing.
        /// </summary>
        /// <example>
        /// For <c>?</c> alone on its line above <c>1</c>: records the join and returns false. For
        /// <c>isA ? // keep</c> above <c>1</c>: records nothing and returns true.
        /// </example>
        private bool JoinBranch(
            SyntaxNode before,
            SyntaxToken operatorToken,
            ExpressionSyntax branch,
            Dictionary<SyntaxToken, SyntaxToken> replacements,
            CancellationToken cancellationToken
        )
        {
            if (node.IsInline(operatorToken, branch.GetFirstToken(), cancellationToken))
            {
                return false;
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                operatorToken.JoinWhitespaceOnlyBoundary(
                    branch,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            if (joined)
            {
                SyntaxToken branchStart = branch.GetFirstToken();

                replacements[operatorToken] = operatorToken.WithTrailingTrivia(trailing);
                replacements[branchStart] = branchStart.WithLeadingTrivia(leading);

                return false;
            }

            return node.IsInline(before.GetLastToken(), operatorToken, cancellationToken);
        }

        /// <summary>
        /// Places <c>?</c> or <c>:</c> at the start of its own line unless protective trivia keeps it trailing.
        /// </summary>
        /// <example>
        /// With operator level 4, <c>isA ?</c> above <c>1</c> becomes <c>isA</c> above <c>? 1</c> once joined;
        /// a trailing operator kept by a comment is unchanged.
        /// </example>
        private (ConditionalExpressionSyntax Node, bool Changed) ReformatOperator(
            SyntaxNode before,
            SyntaxToken operatorToken,
            bool operatorTrailing,
            uint operatorIndentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            operatorTrailing
                ? (node, false)
                : node.ReformatBoundaries(
                    [before, operatorToken],
                    BoundaryLayout.Structural(operatorIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Tests whether this conditional is the when-true or when-false branch of another conditional, directly or
        /// through parentheses, resolved in its registered context. Reads only parentheses and the one conditional
        /// above them.
        /// </summary>
        /// <example>For <c>isB ? 2 : 0</c> in <c>isA ? 1 : isB ? 2 : 0</c> or <c>isA ? 1 : (isB ? 2 : 0)</c>: true.
        /// In <c>isA ? Pick(isB ? 2 : 0) : 1</c> or <c>(isB ? 2 : 0) ? 1 : 0</c>: false.</example>
        private bool IsNested(StructuralHonestyIndentationWalker indentationWalker)
        {
            SyntaxNode current = indentationWalker.GetInContext(node);

            while (current.Parent is ParenthesizedExpressionSyntax parentheses)
            {
                current = parentheses;
            }

            return current.Parent is ConditionalExpressionSyntax parent
                && (current == parent.WhenTrue || current == parent.WhenFalse);
        }

        private bool IsInline(SyntaxToken first, SyntaxToken second, CancellationToken cancellationToken) =>
            first.Span.ConnectsOnTheSameLineWith(second.Span, node.SyntaxTree, cancellationToken);
    }

    /// <summary>
    /// Tests whether a branch is a conditional, directly or inside parentheses.
    /// </summary>
    /// <example><c>isB ? 2 : 0</c> and <c>(isB ? 2 : 0)</c>: true. <c>Pick(isB ? 2 : 0)</c>: false.</example>
    private static bool IsConditional(ExpressionSyntax branch)
    {
        while (branch is ParenthesizedExpressionSyntax parentheses)
        {
            branch = parentheses.Expression;
        }

        return branch is ConditionalExpressionSyntax;
    }

    extension(ConditionalExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this conditional expression's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// b  ?  1  :  2
        /// // After:
        /// b ? 1 : 2
        /// ]]></code></example>
        internal (ConditionalExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this conditional expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Condition) => InlineSeparator.Space,
                _ when left.Is(node.QuestionToken) => InlineSeparator.Space,
                _ when left.Is(node.WhenTrue) => InlineSeparator.Space,
                _ when left.Is(node.ColonToken) => InlineSeparator.Space,
                _ => null
            };
    }
}

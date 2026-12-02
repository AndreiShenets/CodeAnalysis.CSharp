using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InitializerExpressionSyntaxExtensions
{
    private const int CompactEntryLimit = 3;
    private const uint CompactTextLimit = 50;

    extension(InitializerExpressionSyntax node)
    {
        /// <summary>
        /// Formats the braces, entry starts and commas of an object, collection, array, complex-element or
        /// <c>with</c> initializer at its baseline B: entries and interior comments use B + 1, <c>}</c> uses B.
        /// A multiline body chops, joining whitespace-only comma breaks and removing gaps. A compact body expands
        /// when <see cref="WillExpand"/> selects it; compact and multiline empty bodies keep their shape.
        /// The host places <c>{</c>; entry interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 2 with four-space indentation:
        /// <code>
        /// // Before:
        ///         new()
        ///         {
        ///         1
        ///
        ///             , 2
        ///         }
        /// // After:
        ///         new()
        ///         {
        ///             1,
        ///             2
        ///         }
        /// // Before and after (unchanged):
        ///         new() { 1, 2 }
        /// </code></example>
        internal (InitializerExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Spacing may have detached this node; the host-dependent decision reads it in context.
            InitializerExpressionSyntax contextual = indentationWalker.GetInContext(node);

            bool expanded =
                contextual.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
                || contextual.WillExpand(options, indentationWalker, cancellationToken);

            (InitializerExpressionSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBraceToken,
                    result.Expressions.GetWithSeparators(),
                    result.CloseBraceToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Predicts whether this initializer will be multiline after its own formatting at its current position:
        /// it already spans lines, or <see cref="WillExpand"/> expands it. Read-only.
        /// </summary>
        /// <example>
        /// <c>{ A = 1, B = 2, C = 3, D = 4 }</c> returns true (more than three object entries);
        /// <c>{ 1, 2 }</c> at default width returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
            || node.WillExpand(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Whether this list is authored multiline: a break remains at an owned boundary or inside an entry that
        /// will be multiline. A break inside an entry that the entry's owner will join does not count.
        /// </summary>
        /// <example>See <see cref="MultilinePredictionExtensions"/> for the shared rule.</example>
        private bool IsAuthoredMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.OpenBraceToken,
                node.Expressions.GetWithSeparators(),
                node.CloseBraceToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Decides expansion of a nonempty compact body. It expands when an entry will become multiline, the line
        /// exceeds max width, its kind's compact threshold is exceeded, or a body initializer's <c>{</c> starts its
        /// own line. Array and collection bodies expand when <c>{…}</c> is longer than 50 characters; object,
        /// <c>with</c> and complex-element bodies also expand with more than three entries.
        /// </summary>
        /// <remarks>
        /// A body initializer is the direct initializer of a creation or <c>with</c> expression. Value initializers
        /// (after <c>=</c>) and complex-element entries keep a compact body on their own line.
        /// </remarks>
        /// <example>
        /// <code>
        /// new P
        /// { A = 1 }        // true: the body's { starts its own line
        /// x = { 1, 2 }     // false at default width
        /// Inner =
        ///     { X = 1 }    // false: a value body
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Expressions.Count > 0
            && (
                node.ExceedsCompactThreshold(options, cancellationToken)
                || (node.IsBody && node.OpenBraceStartsLine(cancellationToken))
                || node.Expressions.Any(entry => entry.WillBeMultiline(options, indentationWalker, cancellationToken))
                || indentationWalker.IsMaxLineLengthExceeded(node, node, options)
                || node.IsJoinedHostTypeLineExceeded(options, indentationWalker, cancellationToken)
            );

        /// <summary>
        /// Tests a body's line with its host's type joined, when that type spans lines only through breaks its
        /// owners will join. Measured in the available enclosing context from the type through <c>}</c>.
        /// </summary>
        /// <example>At max_line_length = 40, with the creation already below the equals:
        /// <code>
        ///             stackalloc int
        ///
        ///                 [2] { first, second };
        /// // Measures "            stackalloc int[2] { first, second };" (48 columns): true.
        /// </code></example>
        private bool IsJoinedHostTypeLineExceeded(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (GetHostType(node) is not { } type
                || !type.WillJoinToOneLine(options, indentationWalker, cancellationToken)
            )
            {
                return false;
            }

            InitializerExpressionSyntax contextual = indentationWalker.GetInContext(node);

            return GetHostType(contextual) is { } contextualType
                && contextualType.GetFirstToken()
                    .IsJoinedMaxLineLengthExceeded(contextual.CloseBraceToken, options, cancellationToken);

            static TypeSyntax? GetHostType(InitializerExpressionSyntax initializer) =>
                initializer.Parent switch
                {
                    ObjectCreationExpressionSyntax { Initializer: var body } creation when body == initializer =>
                        creation.Type,
                    ArrayCreationExpressionSyntax { Initializer: var body } creation when body == initializer =>
                        creation.Type,
                    StackAllocArrayCreationExpressionSyntax { Initializer: var body } creation
                        when body == initializer
                        => creation.Type,
                    _ => null
                };
        }

        /// <summary>
        /// Applies the kind's compact threshold to the local <c>{…}</c> text, excluding exterior trivia. A compact
        /// initializer that spans lines has only breaks that join, so it measures as joined.
        /// </summary>
        /// <example>
        /// <code>
        /// { A = 1, B = 2, C = 3, D = 4 }                      // object: true, four entries
        /// { 10000, 20000, 30000, 40000, 50000, 60000, 7000 }  // array: false, exactly 50 characters
        /// </code></example>
        private bool ExceedsCompactThreshold(FormattingOptions options, CancellationToken cancellationToken) =>
            (
                node.Kind()
                    is SyntaxKind.ObjectInitializerExpression
                    or SyntaxKind.WithInitializerExpression
                    or SyntaxKind.ComplexElementInitializerExpression
                && node.Expressions.Count > CompactEntryLimit
            )
            || (
                node.HasMultilineSpan(cancellationToken)
                    ? node.OpenBraceToken.IsJoinedSyntaxWidthExceeded(
                        node.CloseBraceToken,
                        CompactTextLimit,
                        options.IndentSize,
                        cancellationToken
                    )
                    : node.OpenBraceToken.IsSyntaxWidthExceeded(
                        node.CloseBraceToken,
                        CompactTextLimit,
                        options.IndentSize,
                        cancellationToken
                    )
            );

        /// <summary>
        /// Identifies a body initializer: the direct initializer of a creation or <c>with</c> expression, whose
        /// <c>{</c> the host places. This is the approved parent-kind observation for initializer roles.
        /// </summary>
        /// <example>
        /// <c>new P { A = 1 }</c> and <c>seed with { A = 1 }</c> return true; <c>int[] a = { 1 }</c> returns false.
        /// </example>
        private bool IsBody =>
            node.Parent
                is BaseObjectCreationExpressionSyntax
                or WithExpressionSyntax
                or ArrayCreationExpressionSyntax
                or ImplicitArrayCreationExpressionSyntax
                or StackAllocArrayCreationExpressionSyntax
                or ImplicitStackAllocArrayCreationExpressionSyntax;

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// {
        ///     1
        ///     , 2
        /// }
        /// // After this operation only:
        /// {
        ///     1, 2
        /// }
        /// </code></example>
        private (InitializerExpressionSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Expressions.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Expressions[index].GetLastToken();
                SyntaxToken comma = node.Expressions.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        private bool OpenBraceStartsLine(CancellationToken cancellationToken) =>
            !node.OpenBraceToken.GetPreviousToken().Span.ConnectsOnTheSameLineWith(
                node.OpenBraceToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    extension(InitializerExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this initializer expression's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// {  1 ,  2  }
        /// // After:
        /// { 1, 2 }
        /// ]]></code></example>
        internal (InitializerExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this initializer expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsSeparatorOf(node.Expressions) => InlineSeparator.Space,
                _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                _ when right.IsSeparatorOf(node.Expressions) => InlineSeparator.None,
                _ => null
            };
    }
}

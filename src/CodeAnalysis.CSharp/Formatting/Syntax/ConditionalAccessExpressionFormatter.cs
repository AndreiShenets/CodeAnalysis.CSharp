using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ConditionalAccessExpressionSyntax"/>.</summary>
/// <example>At chain level 3 with default options:
/// <code>
/// // Before:
///             items?.Next?.Next?.DisplayName
/// // After (this access owns only the first ?. hop, which stays on the head line):
///             items?.Next
///                 ?.Next
///                 ?.DisplayName
/// // Before:
///             items.FilterBy(value)?
///                 .OrderBy(value)
/// // After:
///             items.FilterBy(value)
///                 ?.OrderBy(value)
/// // Before:
///             items
///                 ?[first]
/// // After:
///             items?[first]
/// </code></example>
internal sealed class ConditionalAccessExpressionFormatter
    : SyntaxFormatter<ConditionalAccessExpressionSyntax>
{
    internal static ConditionalAccessExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ConditionalAccessExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ConditionalAccessExpressionSyntax node, FormatContext context)
    {
        if (node.GetConditionalBinding() is not MemberBindingExpressionSyntax)
        {
            _ = context.JoinWhitespaceOnly(node.Expression, node.OperatorToken, InlineSeparator.None);
            _ = context.JoinWhitespaceOnly(node.OperatorToken, node.WhenNotNull, InlineSeparator.None);
        }
        else
        {
            context.MoveBreakBefore(
                node.OperatorToken,
                node.WhenNotNull.GetFirstToken()
            );
        }
    }

    protected override void ReformatLayout(ConditionalAccessExpressionSyntax node, FormatContext context)
    {
        SyntaxToken question = node.OperatorToken;

        if (node.GetConditionalBinding() is not MemberBindingExpressionSyntax)
        {
            PlaceElementBinding(node, context);

            return;
        }

        ExpressionSyntax root = node.GetAccessChainRoot();
        ConnectedAccessChain chain = context.GetAccessChain(root);
        int hop = chain.FindCountedHop(node);
        uint hopIndent = context.GetBaseline(root) + chain.GetHopIndentOffset();

        bool hopBreaks =
            hop > 0
            && (
                chain.WillBreakBefore(hop, includeWidth: true)
                || chain.WillReceiverChopForWidth(hop)
            );

        uint boundIndent =
            hopBreaks
                ? hopIndent
                : context.GetBaseline(node.WhenNotNull);

        _ = context.ReformatBoundary(
            node.Expression,
            question,
            BoundaryLayout.Structural(hopIndent, hopBreaks)
        );

        _ = context.ReformatBoundary(
            question,
            node.WhenNotNull,
            BoundaryLayout.Structural(boundIndent, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(
        ConditionalAccessExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        AccessAndCreationQueries.WillAccessBeMultiline(context, node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ConditionalAccessExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child switch
        {
            _
                when
                    child.Is(parent.OperatorToken)
                    && context.IsLineLeading(child)
                => parent.GetConditionalBinding() is MemberBindingExpressionSyntax
                    ? (
                        parent.GetAccessChainRoot(),
                        context.GetAccessChain(parent.GetAccessChainRoot())
                            .GetHopIndentOffset()
                    )
                    : (
                        context.GetLineLeadingToken(parent.Expression.GetLastToken()),
                        1u
                    ),

            _
                when
                    child.Is(parent.WhenNotNull)
                    && context.IsLineLeading(child)
                => (context.GetLineLeadingToken(parent.OperatorToken), 0u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static void PlaceElementBinding(ConditionalAccessExpressionSyntax node, FormatContext context)
    {
        _ = context.ReformatBoundary(
            node.Expression,
            node.OperatorToken,
            BoundaryLayout.Structural(
                context.GetBaseline(node.OperatorToken),
                breakRequired: false
            )
        );

        _ = context.ReformatBoundary(
            node.OperatorToken,
            node.WhenNotNull,
            BoundaryLayout.Structural(
                context.GetBaseline(node.WhenNotNull),
                breakRequired: false
            )
        );
    }

    private static InlineSeparator? InlineSeparatorFor(
        ConditionalAccessExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ when left.Is(node.OperatorToken) => InlineSeparator.None,
            _ => null
        };
}

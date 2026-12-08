using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="MemberAccessExpressionSyntax"/>.</summary>
/// <example>At chain level 3 with default options:
/// <code>
/// // Before:
///             items.FilterBy(value).OrderBy(value).ThenBy(value)
/// // After (this access owns only the break before .ThenBy; the others own theirs):
///             items.FilterBy(value)
///                 .OrderBy(value)
///                 .ThenBy(value)
/// // Before:
///             items!
///                 .Next!
///                 .FilterBy(value)
/// // After:
///             items
///                 !.Next
///                 !.FilterBy(value)
/// // Before and after (unchanged: two short simple hops):
///             items.FilterBy(value).OrderBy(value)
/// </code></example>
internal sealed class MemberAccessExpressionFormatter : SyntaxFormatter<MemberAccessExpressionSyntax>
{
    internal static MemberAccessExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(MemberAccessExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    /// <summary>Joins the name to the dot, and moves a break after a <c>!</c> hop prefix before it.</summary>
    protected override void Join(MemberAccessExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Name, InlineSeparator.None);

        if (node.Expression is PostfixUnaryExpressionSyntax bang
            && bang.IsKind(SyntaxKind.SuppressNullableWarningExpression)
            && context.OnSameLine(bang.Operand, bang.OperatorToken)
        )
        {
            context.MoveBreakBefore(bang.OperatorToken, node.OperatorToken);
        }
    }

    protected override void ReformatLayout(MemberAccessExpressionSyntax node, FormatContext context)
    {
        ExpressionSyntax root = node.GetAccessChainRoot();
        ConnectedAccessChain chain = context.GetAccessChain(root);
        int hop = chain.FindCountedHop(node);
        uint hopIndent = context.GetBaseline(root) + chain.GetHopIndentOffset();

        bool hopBreaks =
            hop > 0
            && chain.WillBreakBefore(hop, includeWidth: true);

        uint nameIndent =
            hopBreaks
                ? hopIndent
                : context.GetBaseline(node.Name);

        SyntaxToken leading = node.OperatorToken;

        if (node.Expression is PostfixUnaryExpressionSyntax bang
            && bang.IsKind(SyntaxKind.SuppressNullableWarningExpression)
        )
        {
            leading = bang.OperatorToken;
        }

        if (hop > 0)
        {
            _ = context.ReformatBoundary(
                context.PreviousToken(leading),
                leading,
                BoundaryLayout.Structural(hopIndent, hopBreaks)
            );
        }

        _ = context.ReformatBoundary(
            node.OperatorToken,
            node.Name,
            BoundaryLayout.Structural(nameIndent, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(
        MemberAccessExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        AccessAndCreationQueries.WillAccessBeMultiline(context, node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        MemberAccessExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child switch
        {
            _
                when
                    child.Is(parent.OperatorToken)
                    && context.IsLineLeading(child)
                => (
                    parent.GetAccessChainRoot(),
                    context.GetAccessChain(parent.GetAccessChainRoot())
                        .GetHopIndentOffset()
                ),

            _
                when
                    child.Is(parent.Name)
                    && context.IsLineLeading(child)
                => (context.GetLineLeadingToken(parent.OperatorToken), 0u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static InlineSeparator? InlineSeparatorFor(
        MemberAccessExpressionSyntax node,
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

using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="InvocationExpressionSyntax"/>.</summary>
/// <example>At statement level 2:
/// <code><![CDATA[
/// // Before:
///         System.Math.Abs
///             (value);
///         value
///             .CompareTo // guard
///         (value);
/// // After:
///         System.Math.Abs(value);
///         value
///             .CompareTo // guard
///                 (value);
/// ]]></code></example>
internal sealed class InvocationExpressionFormatter : SyntaxFormatter<InvocationExpressionSyntax>
{
    internal static InvocationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(InvocationExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(InvocationExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Expression, node.ArgumentList, InlineSeparator.None);

    protected override void ReformatLayout(InvocationExpressionSyntax node, FormatContext context)
    {
        if (context.OnSameLine(node.Expression, node.ArgumentList))
        {
            return;
        }

        _ = context.ReformatBoundary(
            node.Expression,
            node.ArgumentList,
            BoundaryLayout.Structural(
                context.GetBaseline(node.ArgumentList),
                breakRequired: false
            )
        );
    }

    protected override bool WillBeMultiline(
        InvocationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        AccessAndCreationQueries.WillAccessBeMultiline(context, node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        InvocationExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Is(parent.ArgumentList)
            ? (
                context.GetLineLeadingToken(parent.Expression.GetLastToken()),
                context.IsLineLeading(child) ? 1u : 0u
            )
            : context.GetDefaultChildBaseline(parent, child);

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        InvocationExpressionSyntax node,
        FormatContext context
    ) =>
        node.Expression is GenericNameSyntax
        || (
            node.Expression is MemberAccessExpressionSyntax {
                Name: GenericNameSyntax
            } access
            && (
                access.Expression is not (
                    MemberAccessExpressionSyntax
                    or InvocationExpressionSyntax
                    or ConditionalAccessExpressionSyntax
                    or PostfixUnaryExpressionSyntax
                )
                || context.IsStaticPath(access.Expression)
            )
        )
            ? (node.Expression, node.ArgumentList)
            : null;

    private static InlineSeparator? InlineSeparatorFor(
        InvocationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ => null
        };
}

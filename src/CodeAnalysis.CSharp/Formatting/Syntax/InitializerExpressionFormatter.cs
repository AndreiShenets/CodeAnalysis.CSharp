using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="InitializerExpressionSyntax"/>.</summary>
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
internal sealed class InitializerExpressionFormatter : SyntaxFormatter<InitializerExpressionSyntax>
{
    internal static InitializerExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(InitializerExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(InitializerExpressionSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Expressions);

    protected override void ReformatLayout(InitializerExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool expanded = WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenBraceToken,
            node.Expressions.GetWithSeparators(),
            node.CloseBraceToken,
            indent,
            expanded
        );
    }

    protected override bool WillBeMultiline(InitializerExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.IsAuthoredMultiline(
            node.OpenBraceToken,
            node.Expressions.GetWithSeparators(),
            node.CloseBraceToken,
            includeWidth
        )
        || (
            node.Expressions.Count > 0
            && (
                (
                    node.Kind() is SyntaxKind.ObjectInitializerExpression
                        or SyntaxKind.WithInitializerExpression or SyntaxKind.ComplexElementInitializerExpression
                    && node.Expressions.Count > 3
                )
                || ExceedsCompactWidth(node, context)
                || (IsCreationBody(node) && context.IsLineLeading(node.OpenBraceToken))
                || (
                    includeWidth
                    && (context.IsMaxLineLengthExceeded(node.OpenBraceToken) || IsJoinedHostTypeLineExceeded(node, context))
                )
            )
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        InitializerExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child) ??
        (child.Kind() switch
        {
            SyntaxKind.CloseBraceToken => (parent, 0u),
            _ => context.GetDefaultChildBaseline(parent, child)
        });

    private static bool ExceedsCompactWidth(InitializerExpressionSyntax node, FormatContext context) =>
        context.IsMultiline(node)
            ? context.IsJoinedSyntaxWidthExceeded(node.OpenBraceToken, node.CloseBraceToken, 50)
            : context.IsSyntaxWidthExceeded(node.OpenBraceToken, node.CloseBraceToken, 50);

    private static bool IsCreationBody(InitializerExpressionSyntax node) =>
        node.Parent is BaseObjectCreationExpressionSyntax
            or WithExpressionSyntax
            or ArrayCreationExpressionSyntax
            or ImplicitArrayCreationExpressionSyntax
            or StackAllocArrayCreationExpressionSyntax
            or ImplicitStackAllocArrayCreationExpressionSyntax;

    private static bool IsJoinedHostTypeLineExceeded(InitializerExpressionSyntax node, FormatContext context)
    {
        TypeSyntax? type =
            node.Parent switch
            {
                ObjectCreationExpressionSyntax creation when creation.Initializer == node => creation.Type,
                ArrayCreationExpressionSyntax creation when creation.Initializer == node => creation.Type,
                StackAllocArrayCreationExpressionSyntax creation when creation.Initializer == node => creation.Type,
                _ => null
            };

        return type is not null
            && context.WillJoinToOneLine(type)
            && context.IsJoinedMaxLineLengthExceeded(type.GetFirstToken(), node.CloseBraceToken);
    }

    private static InlineSeparator? InlineSeparatorFor(
        InitializerExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.IsSeparatorOf(node.Expressions) => InlineSeparator.Space,
            _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
            _ when right.IsSeparatorOf(node.Expressions) => InlineSeparator.None,
            _ => null
        };
}

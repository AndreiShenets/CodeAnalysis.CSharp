using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of function pointer type syntax.</summary>
/// <example>At field level 1:
/// <code><![CDATA[
/// // Before:
///     delegate
///         *
///
///     managed
///         <int, void> joined;
///     delegate* // keep
///             managed<int, void> guarded;
/// // After:
///     delegate* managed<int, void> joined;
///     delegate* // keep
///         managed<int, void> guarded;
/// // Before and after (unchanged):
///     delegate * <int, void> spaced;
/// ]]></code></example>
internal sealed class FunctionPointerTypeFormatter : SyntaxFormatter<FunctionPointerTypeSyntax>
{
    internal static FunctionPointerTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(FunctionPointerTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.DelegateKeyword) => InlineSeparator.None,
                    _ when left.Is(node.CallingConvention) => InlineSeparator.None,
                    _ when right.Is(node.CallingConvention) => InlineSeparator.Space,
                    _ when right.Is(node.ParameterList) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(FunctionPointerTypeSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.DelegateKeyword, node.AsteriskToken, InlineSeparator.None);

        if (node.CallingConvention is { } convention)
        {
            _ = context.JoinWhitespaceOnly(node.AsteriskToken, convention, InlineSeparator.Space);
        }

        _ = context.JoinWhitespaceOnly(
            GetTokenBeforeParameterList(node),
            node.ParameterList,
            InlineSeparator.None
        );
    }

    protected override void ReformatLayout(FunctionPointerTypeSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node) + 1;

        _ = context.PlaceHeaderBoundary(
            node.DelegateKeyword,
            node.AsteriskToken,
            indentCount
        );

        if (node.CallingConvention is { } convention)
        {
            _ = context.PlaceHeaderBoundary(node.AsteriskToken, convention, indentCount);
        }

        _ = context.PlaceHeaderBoundary(
            GetTokenBeforeParameterList(node),
            node.ParameterList,
            indentCount
        );
    }

    protected override bool WillBeMultiline(FunctionPointerTypeSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.DelegateKeyword, node.AsteriskToken)
        || (
            node.CallingConvention is { } convention
            && (
                context.StaysSeparated(node.AsteriskToken, convention)
                || context.WillBeMultiline(convention, includeWidth)
            )
        )
        || context.StaysSeparated(
            GetTokenBeforeParameterList(node),
            node.ParameterList
        )
        || context.WillBeMultiline(node.ParameterList, includeWidth);

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        FunctionPointerTypeSyntax node,
        FormatContext context
    ) =>
        node.CallingConvention is { } convention
            ? (convention, node.ParameterList)
            : null;

    private static SyntaxToken GetTokenBeforeParameterList(FunctionPointerTypeSyntax node) =>
        node.CallingConvention?.GetLastToken()
        ?? node.AsteriskToken;
}

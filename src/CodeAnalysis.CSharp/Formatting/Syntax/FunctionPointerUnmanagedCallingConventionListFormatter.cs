using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of function pointer unmanaged calling convention list syntax.</summary>
/// <example>At field level 1:
/// <code><![CDATA[
/// // Before:
///     delegate* unmanaged[Cdecl
///
///         , SuppressGCTransition]<int, void> callback;
/// // After:
///     delegate* unmanaged[
///         Cdecl,
///         SuppressGCTransition
///     ]<int, void> callback;
/// // Before (max_line_length = 40; "    delegate* unmanaged[Cdecl, SuppressGCTransition]<" is 53 columns):
///     delegate* unmanaged[Cdecl, SuppressGCTransition]<int, void> callback;
/// // After (the signature chops through its own visit):
///     delegate* unmanaged[
///         Cdecl,
///         SuppressGCTransition
///     ]<int, void> callback;
/// ]]></code></example>
internal sealed class FunctionPointerUnmanagedCallingConventionListFormatter
    : SyntaxFormatter<FunctionPointerUnmanagedCallingConventionListSyntax>
{
    internal static FunctionPointerUnmanagedCallingConventionListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(
        FunctionPointerUnmanagedCallingConventionListSyntax node,
        FormatContext context
    ) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                    _ when left.IsIn(node.CallingConventions) => InlineSeparator.None,

                    _ when left.IsSeparatorOf(node.CallingConventions)
                        => InlineSeparator.Space,

                    _ => null
                }
        );

    protected override void Join(FunctionPointerUnmanagedCallingConventionListSyntax node, FormatContext context) =>
        context.JoinListCommas(node.CallingConventions);

    protected override void ReformatLayout(
        FunctionPointerUnmanagedCallingConventionListSyntax node,
        FormatContext context
    )
    {
        uint indentCount = context.GetBaseline(node.CloseBracketToken);

        bool expanded =
            WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenBracketToken,
            node.CallingConventions.GetWithSeparators(),
            node.CloseBracketToken,
            indentCount,
            expanded
        );
    }

    protected override bool WillBeMultiline(
        FunctionPointerUnmanagedCallingConventionListSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsAuthoredMultiline(
            node.OpenBracketToken,
            node.CallingConventions.GetWithSeparators(),
            node.CloseBracketToken,
            includeWidth
        )
        || (includeWidth && ExceedsWidth(node, context));

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        FunctionPointerUnmanagedCallingConventionListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.CloseBracketToken =>
                (
                    context.GetLineLeadingToken(parent.OpenBracketToken),
                    0u
                ),

            _
                when
                    child.IsNode
                    || child.IsKind(SyntaxKind.CommaToken)
                => (
                    context.GetLineLeadingToken(parent.OpenBracketToken),
                    1u
                ),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static bool ExceedsWidth(FunctionPointerUnmanagedCallingConventionListSyntax node, FormatContext context) =>
        node.CallingConventions.Count > 0
        && context.NextToken(node.CloseBracketToken) is { RawKind: not 0 } following
        && context.IsMaxLineLengthExceeded(node.OpenBracketToken, context.Root, following);
}

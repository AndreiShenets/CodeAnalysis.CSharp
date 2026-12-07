using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of function pointer calling convention syntax.</summary>
/// <example>At convention level 1:
/// <code>
/// // Before:
///     unmanaged
///         [Cdecl]
///     unmanaged // keep
///
///     [Cdecl]
/// // After:
///     unmanaged[Cdecl]
///     unmanaged // keep
///         [Cdecl]
/// // Before and after (unchanged):
///     unmanaged [Cdecl]
/// </code></example>
internal sealed class FunctionPointerCallingConventionFormatter
    : SyntaxFormatter<FunctionPointerCallingConventionSyntax>
{
    internal static FunctionPointerCallingConventionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(
        FunctionPointerCallingConventionSyntax node,
        FormatContext context
    ) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ManagedOrUnmanagedKeyword) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(FunctionPointerCallingConventionSyntax node, FormatContext context)
    {
        if (node.UnmanagedCallingConventionList is { } list)
        {
            _ = context.JoinWhitespaceOnly(node.ManagedOrUnmanagedKeyword, list, InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(FunctionPointerCallingConventionSyntax node, FormatContext context)
    {
        if (node.UnmanagedCallingConventionList is not { } list)
        {
            return;
        }

        _ = context.PlaceHeaderBoundary(
            node.ManagedOrUnmanagedKeyword,
            list,
            context.GetBaseline(node) + 1
        );
    }

    protected override bool WillBeMultiline(
        FunctionPointerCallingConventionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        node.UnmanagedCallingConventionList is { } list
        && (
            context.StaysSeparated(node.ManagedOrUnmanagedKeyword, list)
            || context.WillBeMultiline(list, includeWidth)
        );
}

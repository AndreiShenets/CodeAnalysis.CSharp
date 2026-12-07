using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of function pointer parameter list syntax.</summary>
/// <example>At field level 1 and max_line_length = 46:
/// <code><![CDATA[
/// // Before:
///     delegate*<int
///
///         , long> first;
///     delegate*<int, long, string, decimal, void>
///         second;
/// // After:
///     delegate*<
///         int,
///         long
///     > first;
///     delegate*<
///         int,
///         long,
///         string,
///         decimal,
///         void
///     >
///         second;
/// ]]></code></example>
internal sealed class FunctionPointerParameterListFormatter
    : SyntaxFormatter<FunctionPointerParameterListSyntax>
{
    internal static FunctionPointerParameterListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(FunctionPointerParameterListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.LessThanToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Parameters) => InlineSeparator.None,
                    _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(FunctionPointerParameterListSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Parameters);

    protected override void ReformatLayout(FunctionPointerParameterListSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node.GreaterThanToken);

        bool expanded =
            context.IsAuthoredMultiline(
                node.LessThanToken,
                node.Parameters.GetWithSeparators(),
                node.GreaterThanToken,
                includeWidth: true
            );

        _ = context.ReformatSeparatedList(
            node.LessThanToken,
            node.Parameters.GetWithSeparators(),
            node.GreaterThanToken,
            indentCount,
            expanded
        );

        if (!expanded && ExceedsWidth(node, context))
        {
            _ = context.ReformatSeparatedList(
                node.LessThanToken,
                node.Parameters.GetWithSeparators(),
                node.GreaterThanToken,
                indentCount,
                expanded: true
            );
        }
    }

    protected override bool WillBeMultiline(
        FunctionPointerParameterListSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsAuthoredMultiline(
            node.LessThanToken,
            node.Parameters.GetWithSeparators(),
            node.GreaterThanToken,
            includeWidth
        )
        || (includeWidth && ExceedsWidth(node, context));

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        FunctionPointerParameterListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.GreaterThanToken =>
                (
                    context.GetLineLeadingToken(parent.LessThanToken),
                    0u
                ),

            _
                when
                    child.IsNode
                    || child.IsKind(SyntaxKind.CommaToken)
                => (
                    context.GetLineLeadingToken(parent.LessThanToken),
                    1u
                ),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static bool ExceedsWidth(FunctionPointerParameterListSyntax node, FormatContext context) =>
        context.IsMaxLineLengthExceeded(node.LessThanToken)
        && (
            node.Parent is not { } type
            || !context.FitsAfterFollowingReduction(type, node.LessThanToken)
        );
}

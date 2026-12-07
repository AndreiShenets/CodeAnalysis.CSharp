using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of generic name syntax.</summary>
/// <example>At field level 1:
/// <code><![CDATA[
/// // Before:
///     System.Tuple
///         <int> first;
///     System.Tuple // type
/// <int> second;
/// // After:
///     System.Tuple<int> first;
///     System.Tuple // type
///         <int> second;
/// ]]></code></example>
internal sealed class GenericNameFormatter
    : SyntaxFormatter<GenericNameSyntax>
{
    internal static GenericNameFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(GenericNameSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Identifier) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(GenericNameSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Identifier, node.TypeArgumentList, InlineSeparator.None);

    protected override void ReformatLayout(GenericNameSyntax node, FormatContext context)
    {
        if (context.OnSameLine(node.Identifier, node.TypeArgumentList))
        {
            return;
        }

        uint indentCount =
            context.GetBaseline(node.TypeArgumentList)
            + (
                context.IsLeading(node.TypeArgumentList.LessThanToken)
                    ? 0u
                    : 1u
            );

        _ = context.ReformatBoundary(
            node.Identifier,
            node.TypeArgumentList,
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(GenericNameSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.Identifier, node.TypeArgumentList)
        || context.WillBeMultiline(node.TypeArgumentList, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        GenericNameSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.TypeArgumentList
            ? (
                context.GetLineLeadingToken(parent.Identifier),
                context.IsLineLeading(child)
                && context.StaysSeparated(parent.Identifier, child)
                    ? 1u
                    : 0u
            )
            : context.GetDefaultChildBaseline(parent, child);
}

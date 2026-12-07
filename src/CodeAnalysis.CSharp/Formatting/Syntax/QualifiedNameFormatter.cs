using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of qualified name syntax.</summary>
/// <example>At field level 1:
/// <code><![CDATA[
/// // Before:
///     System
///         .Int32 first;
///     System // namespace
/// .Int32 second;
/// // After:
///     System.Int32 first;
///     System // namespace
///         .Int32 second;
/// ]]></code></example>
internal sealed class QualifiedNameFormatter
    : SyntaxFormatter<QualifiedNameSyntax>
{
    internal static QualifiedNameFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(QualifiedNameSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Left) => InlineSeparator.None,
                    _ when left.Is(node.DotToken) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(QualifiedNameSyntax node, FormatContext context) =>
        _ = context.JoinSeparatorBoundaries(node.Left, node.DotToken, node.Right);

    protected override void ReformatLayout(QualifiedNameSyntax node, FormatContext context)
    {
        uint indentCount =
            context.GetBaseline(node.DotToken)
            + (context.IsLeading(node.DotToken) ? 0u : 1u);

        _ = context.ReformatBoundaries(
            [node.Left, node.DotToken, node.Right],
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(QualifiedNameSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.Left, node.DotToken)
        || context.StaysSeparated(node.DotToken, node.Right)
        || context.WillBeMultiline(node.Left, includeWidth)
        || context.WillBeMultiline(node.Right, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        QualifiedNameSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.DotToken || child == parent.Right
            ? (
                context.GetLineLeadingToken(parent.GetFirstToken()),
                context.IsLineLeading(child) ? 1u : 0u
            )
            : context.GetDefaultChildBaseline(parent, child);
}

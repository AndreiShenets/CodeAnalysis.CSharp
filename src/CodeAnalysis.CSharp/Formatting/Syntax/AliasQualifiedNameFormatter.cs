using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of alias qualified name syntax.</summary>
/// <example>At field level 1:
/// <code><![CDATA[
/// // Before:
///     global
///         ::System.Int32 first;
///     global // alias
/// ::System.Int32 second;
/// // After:
///     global::System.Int32 first;
///     global // alias
///         ::System.Int32 second;
/// ]]></code></example>
internal sealed class AliasQualifiedNameFormatter
    : SyntaxFormatter<AliasQualifiedNameSyntax>
{
    internal static AliasQualifiedNameFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AliasQualifiedNameSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Alias) => InlineSeparator.None,
                    _ when left.Is(node.ColonColonToken) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(AliasQualifiedNameSyntax node, FormatContext context) =>
        _ = context.JoinSeparatorBoundaries(node.Alias, node.ColonColonToken, node.Name);

    protected override void ReformatLayout(AliasQualifiedNameSyntax node, FormatContext context)
    {
        uint indentCount =
            context.GetBaseline(node.ColonColonToken)
            + (context.IsLeading(node.ColonColonToken) ? 0u : 1u);

        _ = context.ReformatBoundaries(
            [node.Alias, node.ColonColonToken, node.Name],
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(AliasQualifiedNameSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.Alias, node.ColonColonToken)
        || context.StaysSeparated(node.ColonColonToken, node.Name)
        || context.WillBeMultiline(node.Name, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        AliasQualifiedNameSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.ColonColonToken
        || child == parent.Name
            ? (
                context.GetLineLeadingToken(parent.GetFirstToken()),
                context.IsLineLeading(child) ? 1u : 0u
            )
            : context.GetDefaultChildBaseline(parent, child);
}

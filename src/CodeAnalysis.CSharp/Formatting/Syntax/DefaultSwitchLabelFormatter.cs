using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Joins a whitespace-only break between <c>default</c> and <c>.</summary>
/// <example>With label level 3 and default options:
/// <code>
/// // Before:
///             default
///
///                     :
/// // After:
///             default:
/// // Before:
///             default // keep
///                     :
/// // After:
///             default // keep
///             :
/// </code>
/// <c>default  :</c> is unchanged.
/// </example>
internal sealed class DefaultSwitchLabelFormatter
    : SyntaxFormatter<DefaultSwitchLabelSyntax>
{
    internal static DefaultSwitchLabelFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(DefaultSwitchLabelSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Keyword) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(DefaultSwitchLabelSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Keyword, node.ColonToken, InlineSeparator.None);

    protected override void ReformatLayout(DefaultSwitchLabelSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        _ = context.ReformatBoundary(
            node.Keyword,
            node.ColonToken,
            BoundaryLayout.Structural(indent, breakRequired: false)
        );
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        DefaultSwitchLabelSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.ColonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

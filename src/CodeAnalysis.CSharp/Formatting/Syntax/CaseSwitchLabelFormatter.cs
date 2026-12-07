using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the value and colon like control-flow parentheses, with <c>case</c> as the opener and.</summary>
/// <example>With label level 3 and default options:
/// <code>
/// // Before:
///             case 1 +
///                     2:
/// // After (Changed = true; the value interior is unchanged):
///             case
///                 1 +
///                     2
///             :
/// // Before:
///             case 1
///             :
/// // After:
///             case 1:
/// </code>
/// <c>case   1  :</c> is unchanged.
/// </example>
internal sealed class CaseSwitchLabelFormatter
    : SyntaxFormatter<CaseSwitchLabelSyntax>
{
    internal static CaseSwitchLabelFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CaseSwitchLabelSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Keyword) => InlineSeparator.Space,
                    _ when left.Is(node.Value) => InlineSeparator.None,
                    _ => null
                }
        );

    /// <summary>Joins the colon to the value; layout separates it again when the label is separated.</summary>
    protected override void Join(CaseSwitchLabelSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Value, node.ColonToken, InlineSeparator.None);

    protected override void ReformatLayout(CaseSwitchLabelSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool multiline = context.WillBeMultiline(node.Value);

        bool separate =
            multiline
            || !context.OnSameLine(node.Keyword, node.Value);

        _ = context.ReformatBoundary(
            node.Keyword,
            node.Value,
            BoundaryLayout.Structural(indent + 1, breakRequired: multiline)
        );

        _ = context.ReformatBoundary(
            node.Value,
            node.ColonToken,
            BoundaryLayout.Structural(indent, breakRequired: separate)
        );
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        CaseSwitchLabelSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.ColonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

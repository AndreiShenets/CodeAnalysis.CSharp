using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ArgumentSyntax"/>.</summary>
/// <example>At argument level 3:
/// <code><![CDATA[
/// // Before:
///             result:
///             out
///
///                 result
/// // After:
///             result:
///                 out
///                 result
/// // Before:
///             value:value
/// // After:
///             value: value
/// // Before:
///             target: ref items[
///                 0
///             ]
/// // After (the expression is multiline, so the value moves below the name colon):
///             target:
///                 ref items[
///                     0
///                 ]
/// // Before and after (unchanged: an unnamed ref-kind keyword stays with its value):
///             ref items[
///                 0
///             ]
/// ]]></code></example>
internal sealed class ArgumentFormatter : SyntaxFormatter<ArgumentSyntax>
{
    internal static ArgumentFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ArgumentSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void ReformatLayout(ArgumentSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node) + 1;

        if (node.NameColon is { } name)
        {
            SyntaxNodeOrToken start =
                node.RefKindKeyword.RawKind != 0
                    ? node.RefKindKeyword
                    : node.Expression;

            bool breakRequired = context.WillBeMultiline(node.Expression);

            _ = context.ReformatBoundary(name, start, BoundaryLayout.Structural(indent, breakRequired));
        }

        if (node.RefKindKeyword.RawKind != 0)
        {
            _ = context.ReformatBoundary(
                node.RefKindKeyword,
                node.Expression,
                BoundaryLayout.Structural(indent, breakRequired: false)
            );
        }
    }

    protected override bool WillBeMultiline(ArgumentSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth);

    private static InlineSeparator? InlineSeparatorFor(
        ArgumentSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.RefOrOutKeyword) => InlineSeparator.Space,
            _ when left.Is(node.NameColon) => InlineSeparator.Space,
            _ => null
        };
}

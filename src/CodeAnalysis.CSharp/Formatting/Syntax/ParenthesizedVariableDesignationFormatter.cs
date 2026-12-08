using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ParenthesizedVariableDesignationSyntax"/>.</summary>
/// <example>At baseline 2 with four-space indentation:
/// <code>
/// // Before:
///         var (first
///
///             , second, _)
/// // After:
///         var (
///             first,
///             second,
///             _
///         )
/// // Before and after (unchanged):
///         var (key, (code, name))
/// </code></example>
internal sealed class ParenthesizedVariableDesignationFormatter
    : SyntaxFormatter<ParenthesizedVariableDesignationSyntax>
{
    internal static ParenthesizedVariableDesignationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(
        ParenthesizedVariableDesignationSyntax node,
        FormatContext context
    ) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ParenthesizedVariableDesignationSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Variables);

    protected override void ReformatLayout(ParenthesizedVariableDesignationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool expanded = WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenParenToken,
            node.Variables.GetWithSeparators(),
            node.CloseParenToken,
            indent,
            expanded
        );
    }

    protected override bool WillBeMultiline(
        ParenthesizedVariableDesignationSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDefault(node, includeWidth)
        || (
            node.Variables.Count >= 3
            && context.IsSyntaxWidthExceeded(node.OpenParenToken, node.CloseParenToken, 50)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ParenthesizedVariableDesignationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() switch
            {
                SyntaxKind.CloseParenToken => (parent, 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static InlineSeparator? InlineSeparatorFor(
        ParenthesizedVariableDesignationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.IsIn(node.Variables) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Variables) => InlineSeparator.Space,
            _ => null
        };
}

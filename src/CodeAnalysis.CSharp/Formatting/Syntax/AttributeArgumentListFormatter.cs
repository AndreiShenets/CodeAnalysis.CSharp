using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Applies the argument-list profile to an attribute's argument list: joins whitespace-only entry / comma.</summary>
/// <example>At list baseline 2 with default options:
/// <code>
/// // Before:
///         System.Obsolete("x",
///             true)
/// // After (Changed = true):
///         System.Obsolete(
///             "x",
///             true
///         )
/// // Before and after (unchanged):
///         System.Obsolete("x", true)
/// </code></example>
internal sealed class AttributeArgumentListFormatter : SyntaxFormatter<AttributeArgumentListSyntax>
{
    internal static AttributeArgumentListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AttributeArgumentListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(AttributeArgumentListSyntax node, SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.IsIn(node.Arguments) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Arguments) => InlineSeparator.Space,
            _ => null
        };

    protected override void ReformatLayout(AttributeArgumentListSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool authored = IsAuthoredMultiline(node, context, includeWidth: true);
        Normalize(node, context, indent, authored);

        if (!authored && WillChop(node, context, includeWidth: true))
        {
            Normalize(node, context, indent, expanded: true);
        }
    }

    protected override bool WillBeMultiline(AttributeArgumentListSyntax node, FormatContext context, bool includeWidth) =>
        IsAuthoredMultiline(node, context, includeWidth) || WillChop(node, context, includeWidth);

    private static bool IsAuthoredMultiline(AttributeArgumentListSyntax node, FormatContext context, bool includeWidth) =>
        context.IsAuthoredMultiline(node.OpenParenToken, node.Arguments.GetWithSeparators(), node.CloseParenToken, includeWidth);

    private static bool WillChop(AttributeArgumentListSyntax node, FormatContext context, bool includeWidth) =>
        node.Arguments.Count > 0
        && (node.Arguments.Any(argument => context.WillBeMultiline(argument, includeWidth))
            || (includeWidth
                && (context.IsMaxLineLengthExceeded(node.OpenParenToken)
                    || (context.IsMultiline(node)
                        && context.IsJoinedMaxLineLengthExceeded(node.OpenParenToken, node.CloseParenToken)))));

    private static void Normalize(AttributeArgumentListSyntax node, FormatContext context, uint indent, bool expanded)
    {
        for (int index = 0; index < node.Arguments.SeparatorCount; index++)
        {
            _ = context.JoinWhitespaceOnly(node.Arguments[index], node.Arguments.GetSeparator(index), InlineSeparator.None);
        }

        _ = context.ReformatSeparatedList(
            node.OpenParenToken,
            node.Arguments.GetWithSeparators(),
            node.CloseParenToken,
            indent,
            expanded
        );
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        AttributeArgumentListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.CloseParenToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

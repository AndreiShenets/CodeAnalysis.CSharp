using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="MemberBindingExpressionSyntax"/>.</summary>
/// <example>With the <c>?.</c> line at level 3:
/// <code>
/// // Before:
///             items?.
///                 FilterBy(value)
///             items?. // keep
///                     FilterBy(value)
/// // After:
///             items?.FilterBy(value)
///             items?. // keep
///             FilterBy(value)
/// </code></example>
internal sealed class MemberBindingExpressionFormatter : SyntaxFormatter<MemberBindingExpressionSyntax>
{
    internal static MemberBindingExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(MemberBindingExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void ReformatLayout(MemberBindingExpressionSyntax node, FormatContext context) =>
        AccessAndCreationQueries.ReformatHopName(context, node.OperatorToken, node.Name, context.GetBaseline(node.Name));

    protected override bool WillBeMultiline(MemberBindingExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.OperatorToken, node.Name) || context.WillBeMultiline(node.Name, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        MemberBindingExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Is(parent.Name) && context.IsLineLeading(child)
            ? (context.GetLineLeadingToken(parent.OperatorToken), 0u)
            : context.GetDefaultChildBaseline(parent, child);

    private static InlineSeparator? InlineSeparatorFor(
        MemberBindingExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OperatorToken) => InlineSeparator.None,
            _ => null
        };
}

using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Sets the inline gap between this alignment clause's comma and value to the separator of Roslyn's default C#
/// formatter. Line breaks around the value belong to the interpolation's layout.
/// </summary>
/// <example><code><![CDATA[
/// // Before:
/// {n,  5}
/// // After:
/// {n,5}
/// ]]></code></example>
internal sealed class InterpolationAlignmentClauseFormatter : SyntaxFormatter<InterpolationAlignmentClauseSyntax>
{
    internal static InterpolationAlignmentClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(InterpolationAlignmentClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(
        InterpolationAlignmentClauseSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.CommaToken) => InlineSeparator.None,
            _ => null
        };


}

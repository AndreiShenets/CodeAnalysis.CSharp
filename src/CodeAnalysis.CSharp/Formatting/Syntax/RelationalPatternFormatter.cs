using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of relational pattern syntax.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         bool a = n is >
///             5;
/// // After:
///         bool a = n is > 5;
/// // Before:
///         return n is >= // keep
///         0;
/// // After (Changed = true; the comment protects the separation):
///         return n is >= // keep
///             0;
/// </code></example>
internal sealed class RelationalPatternFormatter : SyntaxFormatter<RelationalPatternSyntax>
{
    internal static RelationalPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(RelationalPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(RelationalPatternSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Expression, InlineSeparator.Space);

    protected override void ReformatLayout(RelationalPatternSyntax node, FormatContext context)
    {
        _ = context.ReformatUnaryOperandBoundary(
            node.OperatorToken,
            node.Expression,
            context.GetBaseline(node)
        );
    }

    protected override bool WillBeMultiline(RelationalPatternSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.OperatorToken, node.Expression)
        || context.WillBeMultiline(node.Expression, includeWidth);
}

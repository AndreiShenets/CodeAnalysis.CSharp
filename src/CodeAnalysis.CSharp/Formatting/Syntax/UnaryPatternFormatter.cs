using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of unary pattern syntax.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         bool a = o is not
///             null;
/// // After:
///         bool a = o is not null;
/// // Before:
///         return o is not // keep
///         int;
/// // After (Changed = true; the comment protects the separation):
///         return o is not // keep
///             int;
/// </code></example>
internal sealed class UnaryPatternFormatter : SyntaxFormatter<UnaryPatternSyntax>
{
    internal static UnaryPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(UnaryPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(UnaryPatternSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Pattern, InlineSeparator.Space);

    protected override void ReformatLayout(UnaryPatternSyntax node, FormatContext context)
    {
        _ = context.ReformatUnaryOperandBoundary(
            node.OperatorToken,
            node.Pattern,
            context.GetBaseline(node)
        );
    }

    protected override bool WillBeMultiline(UnaryPatternSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.OperatorToken, node.Pattern)
        || context.WillBeMultiline(node.Pattern, includeWidth);
}

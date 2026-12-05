using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of declaration pattern syntax.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         bool a = o is int
///             k;
/// // After:
///         bool a = o is int k;
/// // Before:
///         return o is string // keep
///         s;
/// // After (Changed = true; the comment protects the separation):
///         return o is string // keep
///             s;
/// </code></example>
internal sealed class DeclarationPatternFormatter : SyntaxFormatter<DeclarationPatternSyntax>
{
    internal static DeclarationPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(DeclarationPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Type) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(DeclarationPatternSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Type, node.Designation, InlineSeparator.Space);

    protected override void ReformatLayout(DeclarationPatternSyntax node, FormatContext context)
    {
        _ = context.ReformatUnaryOperandBoundary(
            node.Type,
            node.Designation,
            context.GetBaseline(node)
        );
    }

    protected override bool WillBeMultiline(DeclarationPatternSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.Type, node.Designation)
        || context.WillBeMultiline(node.Type, includeWidth)
        || context.WillBeMultiline(node.Designation, includeWidth);
}

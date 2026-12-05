using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of var pattern syntax.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         bool a = o is var
///             x;
/// // After:
///         bool a = o is var x;
/// // Before:
///         return o is var // keep
///         w;
/// // After (Changed = true; the comment protects the separation):
///         return o is var // keep
///             w;
/// </code></example>
internal sealed class VarPatternFormatter : SyntaxFormatter<VarPatternSyntax>
{
    internal static VarPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(VarPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.VarKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(VarPatternSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.VarKeyword, node.Designation, InlineSeparator.Space);

    protected override void ReformatLayout(VarPatternSyntax node, FormatContext context)
    {
        _ = context.ReformatUnaryOperandBoundary(
            node.VarKeyword,
            node.Designation,
            context.GetBaseline(node)
        );
    }

    protected override bool WillBeMultiline(VarPatternSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.VarKeyword, node.Designation)
        || context.WillBeMultiline(node.Designation, includeWidth);
}

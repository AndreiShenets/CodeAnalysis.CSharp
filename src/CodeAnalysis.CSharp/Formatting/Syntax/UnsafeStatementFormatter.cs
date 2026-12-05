using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Starts the unsafe block on its own line at the statement baseline, even when compact, removing blank.</summary>
/// <example>With statement level 2:
/// <code>
/// // Before:
///         unsafe { }
/// // After:
///         unsafe
///         { }
/// </code>
/// </example>
internal sealed class UnsafeStatementFormatter : SyntaxFormatter<UnsafeStatementSyntax>
{
    internal static UnsafeStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(UnsafeStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.UnsafeKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(UnsafeStatementSyntax node, FormatContext context) =>
        _ = context.ReformatBoundary(
            node.UnsafeKeyword,
            node.Block,
            BoundaryLayout.Structural(context.GetBaseline(node), breakRequired: true)
        );
}

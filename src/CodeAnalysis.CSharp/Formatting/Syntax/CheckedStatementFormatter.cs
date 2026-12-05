using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Starts the checked or unchecked block on its own line at the statement baseline, even when compact.</summary>
/// <example>With statement level 2:
/// <code>
/// // Before:
///         unchecked { }
/// // After:
///         unchecked
///         { }
/// </code>
/// </example>
internal sealed class CheckedStatementFormatter : SyntaxFormatter<CheckedStatementSyntax>
{
    internal static CheckedStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CheckedStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Keyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(CheckedStatementSyntax node, FormatContext context) =>
        _ = context.ReformatBoundary(
            node.Keyword,
            node.Block,
            BoundaryLayout.Structural(context.GetBaseline(node), breakRequired: true)
        );
}

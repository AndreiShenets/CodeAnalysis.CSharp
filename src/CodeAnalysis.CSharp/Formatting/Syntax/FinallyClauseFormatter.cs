using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Starts the finally block on its own line at the clause baseline, removing blank lines before it.</summary>
/// <example>With clause level 2:
/// <code>
/// // Before:
///         finally { }
/// // After:
///         finally
///         { }
/// </code>
/// </example>
internal sealed class FinallyClauseFormatter : SyntaxFormatter<FinallyClauseSyntax>
{
    internal static FinallyClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(FinallyClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.FinallyKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(FinallyClauseSyntax node, FormatContext context) =>
        _ = context.ReformatBoundary(
            node.FinallyKeyword,
            node.Block,
            BoundaryLayout.Structural(context.GetBaseline(node), breakRequired: true)
        );
}

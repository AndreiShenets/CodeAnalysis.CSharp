using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of join into clause syntax.</summary>
/// <example>With the join at baseline 3:
/// <code>
/// // Before:
/// into
///
/// matches
/// // After:
/// into
///     matches
/// </code></example>
internal sealed class JoinIntoClauseFormatter : SyntaxFormatter<JoinIntoClauseSyntax>
{
    internal static JoinIntoClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(JoinIntoClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.IntoKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(JoinIntoClauseSyntax node, FormatContext context)
    {
        _ = context.ReformatBoundary(
            node.IntoKeyword,
            node.Identifier,
            BoundaryLayout.Structural(context.GetBaseline(node) + 1, breakRequired: false)
        );
    }
}

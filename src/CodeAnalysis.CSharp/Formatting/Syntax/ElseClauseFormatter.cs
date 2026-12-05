using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the else clause's statement.</summary>
/// <example>With clause level 2 and default options:
/// <code>
/// // Before:
///         else
///             if (b)
/// // After (Changed = true; the nested if places its own parts):
///         else if (b)
/// // Before:
///         else return;
/// // After:
///         else
///             return;
/// </code>
/// <c>else // note</c> followed by a nested if keeps the comment and places <c>if</c> at level 3.
/// </example>
internal sealed class ElseClauseFormatter : SyntaxFormatter<ElseClauseSyntax>
{
    internal static ElseClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ElseClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ElseKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(ElseClauseSyntax node, FormatContext context)
    {
        if (node.Statement is IfStatementSyntax)
        {
            _ = context.JoinWhitespaceOnly(node.ElseKeyword, node.Statement, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(ElseClauseSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        uint bodyIndent = node.Statement is BlockSyntax ? indent : indent + 1;

        _ = context.ReformatBoundary(
            node.ElseKeyword,
            node.Statement,
            BoundaryLayout.Structural(bodyIndent, breakRequired: node.Statement is not IfStatementSyntax)
        );
    }
}

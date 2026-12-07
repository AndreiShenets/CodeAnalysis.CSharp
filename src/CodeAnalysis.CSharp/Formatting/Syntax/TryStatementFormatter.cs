using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the try block and each immediate catch/finally clause at the statement baseline.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         try { }
///         catch { } finally { }
/// // After:
///         try
///         { }
///         catch { }
///         finally { }
/// </code>
/// <c>try { } finally { }</c> that fits on its line is unchanged (<c>Changed = false</c>).
/// </example>
internal sealed class TryStatementFormatter
    : SyntaxFormatter<TryStatementSyntax>
{
    internal static TryStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TryStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.TryKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Block) => InlineSeparator.Space,
                    _ when left.IsIn(node.Catches) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(TryStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool separate =
            context.WillBeMultiline(node, includeWidth: false)
            || node.Block
                .Statements
                .Count
                > 0
            || context.IsMaxLineLengthExceeded(node.TryKeyword, node);

        List<SyntaxNodeOrToken> parts = [node.TryKeyword, node.Block];
        parts.AddRange(node.Catches.Select(clause => (SyntaxNodeOrToken)clause));

        if (node.Finally is { } finallyClause)
        {
            parts.Add(finallyClause);
        }

        _ = context.ReformatBoundaries(parts, BoundaryLayout.Structural(indent, breakRequired: separate));
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TryStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.CatchClause or SyntaxKind.FinallyClause
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the yield keywords, optional value, and terminator.</summary>
/// <example>At statement baseline 2 with default options:
/// <code>
/// // Before:
///         yield
///
///   return
///                 1
///                 ;
/// // After:
///         yield
///             return
///             1;
/// // Before:
///         yield break // keep
///                 ;
/// // After (the comment protects the terminator):
///         yield break // keep
///         ;
/// // Before and after (unchanged):
///         yield  return  1  ;
/// </code></example>
internal sealed class YieldStatementFormatter : SyntaxFormatter<YieldStatementSyntax>
{
    internal static YieldStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(YieldStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.YieldKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ when right.Is(node.Expression) => InlineSeparator.Space,
                    _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(YieldStatementSyntax node, FormatContext context) =>
        _ = context.JoinTerminator(node);

    protected override void ReformatLayout(YieldStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        BoundaryLayout continuation = BoundaryLayout.Structural(indent + 1, breakRequired: false);
        _ = context.ReformatBoundary(node.YieldKeyword, node.ReturnOrBreakKeyword, continuation);

        if (node.Expression is { } expression)
        {
            _ = context.ReformatBoundary(
                node.ReturnOrBreakKeyword,
                expression,
                BoundaryLayout.Structural(
                    indent + 1,
                    breakRequired: context.RequiresLeadingLine(expression)
                )
            );
        }

        SyntaxNodeOrToken last =
            (SyntaxNodeOrToken?)node.Expression
            ?? node.ReturnOrBreakKeyword;

        _ = context.ReformatBoundary(
            last,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(YieldStatementSyntax node, FormatContext context, bool includeWidth) =>
        context.WillBeMultilineWithJoinedTerminator(node, node.SemicolonToken, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        YieldStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.SemicolonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

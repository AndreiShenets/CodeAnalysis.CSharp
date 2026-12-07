using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the return value and terminator.</summary>
/// <example>At statement baseline 2 with default options:
/// <code>
/// // Before:
///         return
///
///                 1
///                 ;
/// // After:
///         return
///             1;
/// // Before:
///         return 1 // keep
///                 ;
/// // After (the comment protects the terminator):
///         return 1 // keep
///         ;
/// // Before and after (unchanged):
///         return  1  ;
/// </code></example>
internal sealed class ReturnStatementFormatter
    : SyntaxFormatter<ReturnStatementSyntax>
{
    internal static ReturnStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ReturnStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ when right.Is(node.Expression) => InlineSeparator.Space,
                    _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(ReturnStatementSyntax node, FormatContext context) =>
        _ = context.JoinTerminator(node);

    protected override void ReformatLayout(ReturnStatementSyntax node, FormatContext context) =>
        _ = context.ReformatJumpStatement(
            node.ReturnKeyword,
            node.Expression,
            node.SemicolonToken,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(ReturnStatementSyntax node, FormatContext context, bool includeWidth) =>
        context.WillBeMultilineWithJoinedTerminator(node, node.SemicolonToken, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ReturnStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.SemicolonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

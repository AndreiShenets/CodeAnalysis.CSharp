using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the exception expression and terminator.</summary>
/// <example>At statement baseline 2 with default options:
/// <code>
/// // Before:
///         throw
///
///                 new System.InvalidOperationException()
///                 ;
/// // After:
///         throw
///             new System.InvalidOperationException();
/// // Before:
///         throw
///             ;
/// // After:
///         throw;
/// // Before and after (unchanged: the comment protects the terminator):
///         throw e // keep
///         ;
/// </code></example>
internal sealed class ThrowStatementFormatter
    : SyntaxFormatter<ThrowStatementSyntax>
{
    internal static ThrowStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ThrowStatementSyntax node, FormatContext context) =>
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

    protected override void Join(ThrowStatementSyntax node, FormatContext context) =>
        _ = context.JoinTerminator(node);

    protected override void ReformatLayout(ThrowStatementSyntax node, FormatContext context) =>
        _ = context.ReformatJumpStatement(
            node.ThrowKeyword,
            node.Expression,
            node.SemicolonToken,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(ThrowStatementSyntax node, FormatContext context, bool includeWidth) =>
        context.WillBeMultilineWithJoinedTerminator(node, node.SemicolonToken, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ThrowStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.SemicolonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

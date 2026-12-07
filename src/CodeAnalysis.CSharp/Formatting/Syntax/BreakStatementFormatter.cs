using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Joins a whitespace-only break before <c>;</c> with no space, places a separated label name at the statement.</summary>
/// <example>At statement baseline 2 with default options:
/// <code>
/// // Before:
///         break
///                 outer
///             ;
/// // After:
///         break
///             outer;
/// // Before and after (unchanged: the comment protects the terminator):
///         break // keep
///         ;
/// </code></example>
internal sealed class BreakStatementFormatter
    : SyntaxFormatter<BreakStatementSyntax>
{
    internal static BreakStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(BreakStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                    _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                    _ when left.Is(node.BreakKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(BreakStatementSyntax node, FormatContext context) =>
        _ = context.JoinTerminator(node);

    protected override void ReformatLayout(BreakStatementSyntax node, FormatContext context) =>
        _ = context.ReformatJumpStatement(
            node.BreakKeyword,
#pragma warning disable RSEXPERIMENTAL006 // A labeled jump name is a preview API in Roslyn 5.9.
            node.Name,
#pragma warning restore RSEXPERIMENTAL006
            node.SemicolonToken,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(BreakStatementSyntax node, FormatContext context, bool includeWidth) =>
        context.WillBeMultilineWithJoinedTerminator(node, node.SemicolonToken, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BreakStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.SemicolonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

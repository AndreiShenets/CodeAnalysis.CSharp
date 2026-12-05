using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Owns a block's interior: statement starts one level in, the closing brace at the block baseline, and blank
/// lines around statements that stay multiline. The host places the block itself through the gap before <c>{</c>.
/// </summary>
/// <example>At block level 1:
/// <code>
/// // Before:
///     { a(); b(); }
/// // After:
///     {
///         a();
///         b();
///     }
/// </code></example>
internal sealed class BlockFormatter : SyntaxFormatter<BlockSyntax>
{
    internal static BlockFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(BlockSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    // An empty statement follows a brace with no space: {; }, { { }; }.
                    _ when right.IsKind(SyntaxKind.EmptyStatement)
                        && left.LastToken().Kind() is SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken
                        => InlineSeparator.None,
                    _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                    _ when left.IsIn(node.Statements) && right.IsIn(node.Statements) => InlineSeparator.Space,
                    _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(BlockSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        ReformatInterior(node, context, indentCount, expandForWidth: false);

        if (IsCompactCommentOnly(node, context)
            && context.IsMaxLineLengthExceeded(node.OpenBraceToken, node)
        )
        {
            ReformatInterior(node, context, indentCount, expandForWidth: true);
        }
    }

    protected override void FormatAfterChildren(BlockSyntax node, FormatContext context) =>
        ReformatLayout(node, context);

    protected override bool WillBeMultiline(BlockSyntax node, FormatContext context, bool includeWidth) =>
        node.Statements.Count > 0
        || !context.OnSameLine(node.OpenBraceToken, node.CloseBraceToken)
        || (
            includeWidth
            && IsCompactCommentOnly(node, context)
            && context.IsMaxLineLengthExceeded(node.OpenBraceToken, node)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BlockSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            // Statement starts have a structural level even before the block moves them; a nested block is a
            // statement here, not a host's body.
            _ when child.AsNode() is StatementSyntax => (parent, 1),
            SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken => (parent, 0),
            _ => context.GetDefaultChildBaseline(parent, child)
        };

    /// <summary>
    /// Places a host's body: the gap before <c>{</c> uses a structural layout at <paramref name="indentCount"/>.
    /// </summary>
    internal static bool Place(
        BlockSyntax body,
        FormatContext context,
        uint indentCount,
        bool breakRequired
    ) =>
        context.ReformatBoundary(
            context.PreviousToken(body.OpenBraceToken),
            body,
            BoundaryLayout.Structural(indentCount: indentCount, breakRequired: breakRequired)
        );

    /// <summary>Tests for an empty one-line block holding only a comment: <c>{ /* note */ }</c>.</summary>
    private static bool IsCompactCommentOnly(BlockSyntax node, FormatContext context) =>
        node.Statements.Count == 0
        && context.OnSameLine(node.OpenBraceToken, node.CloseBraceToken)
        && context.HasCommentInGap(node.OpenBraceToken, node.CloseBraceToken);

    private static void ReformatInterior(
        BlockSyntax node,
        FormatContext context,
        uint indentCount,
        bool expandForWidth
    )
    {
        bool expanded =
            expandForWidth
            || node.Statements.Count > 0
            || !context.OnSameLine(node.OpenBraceToken, node.CloseBraceToken);

        SyntaxNodeOrToken previous = node.OpenBraceToken;
        StatementSyntax? previousStatement = null;

        foreach (StatementSyntax statement in node.Statements)
        {
            uint statementIndent = StatementLayout.GetStartIndent(statement, indentCount + 1);

            BoundaryLayout layout =
                previousStatement is null
                    ? BoundaryLayout.BlockStart(indentCount: statementIndent)
                    : BoundaryLayout.BetweenStatements(indentCount: statementIndent);

            _ = context.ReformatBoundary(previous, statement, layout);

            if (previousStatement is not null
                && (
                    context.StaysMultiline(previousStatement)
                    || context.StaysMultiline(statement)
                )
            )
            {
                _ = context.EnsureBlankLines(previous, statement);
            }

            previous = statement;
            previousStatement = statement;
        }

        BoundaryLayout closingLayout =
            node.Statements.Count == 0
                ? BoundaryLayout.EmptyBlock(
                    codeIndent: indentCount,
                    commentIndent: indentCount + 1,
                    breakRequired: expanded
                )
                : BoundaryLayout.BlockEnd(codeIndent: indentCount, commentIndent: indentCount + 1);

        _ = context.ReformatBoundary(previous, node.CloseBraceToken, closingLayout);
    }
}

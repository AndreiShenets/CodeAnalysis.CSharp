using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Joins a whitespace-only break before <c>;</c> with no space, places separated target parts (<c>case</c>.</summary>
/// <example>At statement baseline 3 with default options:
/// <code>
/// // Before:
///             goto
///
///                     case 2
///                 ;
/// // After:
///             goto
///                 case 2;
/// // Before and after (unchanged: the comment protects the terminator):
///             goto end // keep
///             ;
/// </code></example>
internal sealed class GotoStatementFormatter : SyntaxFormatter<GotoStatementSyntax>
{
    internal static GotoStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(GotoStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                    _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                    _ when left.Is(node.GotoKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.CaseOrDefaultKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(GotoStatementSyntax node, FormatContext context) =>
        _ = context.JoinTerminator(node);

    protected override void ReformatLayout(GotoStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        List<SyntaxNodeOrToken> parts = [node.GotoKeyword];

        if (node.CaseOrDefaultKeyword.RawKind != 0)
        {
            parts.Add(node.CaseOrDefaultKeyword);
        }

        if (node.Expression is { } expression)
        {
            parts.Add(expression);
        }

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Structural(indent + 1, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            context.PreviousToken(node.SemicolonToken),
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(GotoStatementSyntax node, FormatContext context, bool includeWidth) =>
        context.WillBeMultilineWithJoinedTerminator(node, node.SemicolonToken, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        GotoStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.SemicolonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}

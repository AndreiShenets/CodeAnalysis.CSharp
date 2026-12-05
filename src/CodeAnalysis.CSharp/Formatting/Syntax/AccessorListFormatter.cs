using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Normalizes brace/direct-accessor boundaries before measuring a compact list's current opener line.
/// Authored multiline shape, an opener starting its own line, and excess line width chop direct accessors
/// at the list baseline +1, with the closer at baseline. Fitting inline spacing and authored
/// inter-accessor grouping survive. Only the list's own opener placement is observed, never its host.
/// The walker supplies current enclosing measurement context without registering the candidate.
/// The host owns opener placement; accessor interiors are left to ordinary child traversal.
/// </summary>
/// <example>At baseline 1, with default indentation and max_line_length = 52:
/// <code>
/// // Before:
/// class C
/// {
///     public int Initialized { get =&gt; 0; set =&gt; System.GC.KeepAlive(value); }
/// }
/// // After this operation alone (the host still owns moving the opener below its header):
/// class C
/// {
///     public int Initialized {
///         get =&gt; 0;
///         set =&gt; System.GC.KeepAlive(value);
///     }
/// }
/// </code>
/// A fitting compact list such as <c>public int P { get; set; }</c> stays unchanged.
/// </example>
/// <example>At baseline 1, an opener starting its own line expands the list:
/// <code>
/// // Before:
///     public int P
///     { get; set; }
/// // After:
///     public int P
///     {
///         get;
///         set;
///     }
/// </code></example>
internal sealed class AccessorListFormatter : SyntaxFormatter<AccessorListSyntax>
{
    internal static AccessorListFormatter Instance { get; } = new();

    protected override void ReformatLayout(AccessorListSyntax node, FormatContext context)
    {
        if (node.Accessors.Count == 0)
        {
            return;
        }

        uint indentCount = context.GetBaseline(node);

        // An opener on its own line already gives the list a block shape; a compact interior would hide it.
        // An accessor that will be multiline expands the list in the same pass, before accessors are visited;
        // a break inside an accessor that its owners will join does not.
        bool expanded =
            context.HasBreakBetweenDirectParts(node)
            || context.IsLeading(node.OpenBraceToken)
            || node.Accessors.Any(
                accessor => context.WillBeMultiline(accessor)
            );

        _ = ReformatInterior(node, context, indentCount, expanded);

        // A compact list that spans lines has only breaks its accessors will join, so it measures as joined; a
        // declaration type whose only breaks its owners will join is measured joined on the opener's line.
        if (!expanded
            && (
                context.IsMaxLineLengthExceeded(node.GetFirstToken())
                || (
                    node.Parent is BasePropertyDeclarationSyntax { Type: { } type } declaration
                    && (context.WillJoinToOneLine(type) || IsWrittenJoinable(type))
                    && context.IsJoinedPartLineExceeded(node.OpenBraceToken, type, declaration) == true
                )
                || (
                    context.IsMultiline(node)
                    && context.IsJoinedMaxLineLengthExceeded(node.OpenBraceToken, node.CloseBraceToken)
                )
            )
        )
        {
            _ = ReformatInterior(node, context, indentCount, true);
        }

    }

    internal static bool WillExpandForWidth(AccessorListSyntax node, FormatContext context, SyntaxNode host) =>
        node.Accessors.Count > 0
        && !context.IsMultiline(node)
        && context.IsMaxLineLengthExceeded(node.OpenBraceToken, host);

    /// <summary>
    /// Tests whether a type was written across lines with only whitespace between its tokens, so its owners join it
    /// even after a width step of its own chopped part of it.
    /// </summary>
    /// <example><c>System.Action</c> / <c>&lt;int&gt;</c>: true.</example>
    private static bool IsWrittenJoinable(TypeSyntax type)
    {
        bool multiline = false;
        SyntaxToken last = type.GetLastToken();

        for (SyntaxToken token = type.GetFirstToken(); token != last; token = token.GetNextToken())
        {
            foreach (SyntaxTrivia trivia in token.TrailingTrivia.AddRange(token.GetNextToken().LeadingTrivia))
            {
                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    multiline = true;
                }
                else if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    return false;
                }
            }
        }

        return multiline;
    }

    private static bool ReformatInterior(AccessorListSyntax node, FormatContext context, uint indentCount, bool expanded)
    {
        bool firstChanged =
            context.ReformatBoundaries([node.OpenBraceToken, node.Accessors[0]], expanded
                    ? BoundaryLayout.BlockStart(indentCount + 1)
                    : BoundaryLayout.Structural(indentCount + 1, breakRequired: false));

        bool accessorsChanged =
            context.ReformatBoundaries(node.Accessors, BoundaryLayout.Grouped(indentCount + 1, breakRequired: expanded));

        bool closerChanged =
            context.ReformatBoundaries([node.Accessors[node.Accessors.Count - 1], node.CloseBraceToken], expanded
                    ? BoundaryLayout.BlockEnd(codeIndent: indentCount, commentIndent: indentCount + 1)
                    : BoundaryLayout.Structural(indentCount, breakRequired: false).WithCommentIndent(indentCount + 1));

        return firstChanged || accessorsChanged || closerChanged;
    }

    protected override void NormalizeInlineSpacing(AccessorListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(AccessorListSyntax node, SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.IsIn(node.Accessors) => InlineSeparator.Space,
            _ => null
        };
}

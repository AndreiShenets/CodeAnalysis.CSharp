using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="BracketedParameterListSyntax"/>.</summary>
/// <example>At baseline 1, with default indentation and max_line_length = 30:
/// <code>
/// // Before:
/// class C
/// {
///     public int this[int first, int second] =&gt; 0;
/// }
/// // After this operation alone (the indexer owns arrow placement):
/// class C
/// {
///     public int this[
///         int first,
///         int second
///     ] =&gt; 0;
/// }
/// </code></example>
internal sealed class BracketedParameterListFormatter : SyntaxFormatter<BracketedParameterListSyntax>
{
    internal static BracketedParameterListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(BracketedParameterListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void ReformatLayout(BracketedParameterListSyntax node, FormatContext context)
    {
        if (node.Parameters.Count == 0)
        {
            return;
        }

        uint indent = context.GetBaseline(node);

        bool expanded =
            context.IsAuthoredMultiline(node.OpenBracketToken, node.Parameters.GetWithSeparators(), node.CloseBracketToken);

        AccessAndCreationQueries.JoinCommas(context, node.Parameters);

        _ = context.ReformatSeparatedList(
            node.OpenBracketToken,
            node.Parameters.GetWithSeparators(),
            node.CloseBracketToken,
            indent,
            expanded
        );

        if (!expanded && node.Parameters.Count > 0 && WillChop(node, context, includeWidth: true))
        {
            _ = context.ReformatSeparatedList(
                node.OpenBracketToken,
                node.Parameters.GetWithSeparators(),
                node.CloseBracketToken,
                indent,
                expanded: true
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BracketedParameterListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child) ??
        (child.Kind() switch
        {
            SyntaxKind.CloseBracketToken => (parent, 0u),
            SyntaxKind.CommaToken => (parent, 1u),
            _ => context.GetDefaultChildBaseline(parent, child)
        });

    private static bool WillChop(BracketedParameterListSyntax node, FormatContext context, bool includeWidth) =>
        includeWidth
        && (context.IsMaxLineLengthExceeded(node.OpenBracketToken));

    internal static bool FitsAfterParameterChopping(
        BracketedParameterListSyntax node,
        FormatContext context,
        SyntaxNode bound,
        SyntaxToken tokenOnLine,
        uint indent
    ) =>
        node.Parameters.Count > 0
        && !context.IsMultiline(node)
        && context.OnSameLine(tokenOnLine, node.OpenBracketToken)
        && !context.GetTrailingTrivia(node.OpenBracketToken).Any(
            static trivia => trivia.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia)
        )
        && !context.IsMaxLineLengthExceeded(tokenOnLine, bound, indent, node.OpenBracketToken);

    private static InlineSeparator? InlineSeparatorFor(
        BracketedParameterListSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
            _ when left.IsIn(node.Parameters) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
            _ => null
        };
}

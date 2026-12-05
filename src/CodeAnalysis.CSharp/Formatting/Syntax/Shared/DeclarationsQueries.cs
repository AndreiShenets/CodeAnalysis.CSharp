using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

internal static class DeclarationsQueries
{
    internal static bool NameEqualsStaysMultiline(this FormatContext context, NameEqualsSyntax node) =>
        context.IsMultiline(node)
        && (!context.GetTrailingTrivia(node.EqualsToken).Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            || !context.CanJoin(node.EqualsToken)
            || context.OnSameLine(node.Name, node.EqualsToken));

    /// <summary>
    /// Tests whether the header line fits once the parameter list chops: the list is not already written
    /// multiline (unless it will chop), opens on the line of <paramref name="tokenOnLine"/>, and nothing but
    /// whitespace and breaks follows its opener.
    /// </summary>
    internal static bool FitsAfterParameterChopping(
        this FormatContext context,
        BaseParameterListSyntax list,
        SyntaxNode host,
        SyntaxToken tokenOnLine,
        uint indentCount,
        bool willChop = false
    )
    {
        SyntaxToken opener = list.GetFirstToken();

        return list.Parameters.Count != 0
            && (willChop || !context.IsMultiline(list))
            && context.OnSameLine(tokenOnLine, opener)
            && context.GetTrailingTrivia(opener).All(static trivia =>
                trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia)
            )
            && !context.IsMaxLineLengthExceeded(tokenOnLine, host, indentCount, opener);
    }

    /// <summary>
    /// Tests whether the declaration line fits once its declarators split: after the first comma, or after the
    /// first initializer's value split.
    /// </summary>
    internal static bool FitsAfterDeclaratorSplits(
        this FormatContext context,
        VariableDeclarationSyntax declaration,
        SyntaxNode host,
        uint indentCount
    )
    {
        if (declaration.Variables.Count > 1)
        {
            SyntaxToken comma = declaration.Variables.GetSeparator(0);

            if (context.OnSameLine(context.PreviousToken(comma), comma)
                && !context.IsMaxLineLengthExceeded(comma, host, indentCount, comma)
            )
            {
                return true;
            }
        }

        return declaration.Variables.Count > 0
            && declaration.Variables[0].Initializer is { } initializer
            && context.FitsAfterValueSplit(initializer, host, declaration.GetFirstToken(), indentCount);
    }

    /// <summary>
    /// Tests whether two header tokens will share a line once the header's parts join their own breaks: every break
    /// between them sits inside a part whose owner will join it. Predicts without width.
    /// </summary>
    /// <example><c>int</c> / <c>[] M()</c>: true for <c>int</c> and <c>M</c>, since the array type joins.
    /// <c>int</c> / <c>M()</c>: false, since the method keeps its own break.</example>
    internal static bool ConnectsAfterPartJoins(
        this FormatContext context,
        SyntaxNode declaration,
        SyntaxToken first,
        SyntaxToken last
    )
    {
        SyntaxToken token = first;

        while (token.SpanStart < last.SpanStart)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            SyntaxToken next = context.NextToken(token);

            if (next.RawKind == 0)
            {
                break;
            }

            if (!context.OnSameLine(token, next))
            {
                SyntaxNode owner = token.Parent!;

                while (!owner.Span.Contains(next.Span))
                {
                    owner = owner.Parent!;
                }

                if (owner == declaration || context.WillBeMultiline(owner, includeWidth: false))
                {
                    return false;
                }
            }

            token = next;
        }

        return true;
    }
}

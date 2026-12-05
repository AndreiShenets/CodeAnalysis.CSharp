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

    internal static bool FitsAfterParameterChopping(
        this FormatContext context,
        ParameterListSyntax list,
        SyntaxNode bound,
        SyntaxToken tokenOnLine,
        uint indent,
        bool willChop = false
    ) =>
        list.Parameters.Count != 0
        && (willChop || !context.IsMultiline(list))
        && context.OnSameLine(tokenOnLine, list.OpenParenToken)
        && context.GetTrailingTrivia(list.OpenParenToken).All(static trivia =>
            trivia.Kind() is SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia)
        && !context.IsMaxLineLengthExceeded(tokenOnLine, bound, indent, list.OpenParenToken);
}

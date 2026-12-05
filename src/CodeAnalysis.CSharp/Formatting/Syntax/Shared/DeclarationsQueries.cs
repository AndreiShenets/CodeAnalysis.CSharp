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
        context.WillBeMultiline(node, includeWidth: false)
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
            && (willChop || !context.WillBeMultiline(list, includeWidth: false))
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
}

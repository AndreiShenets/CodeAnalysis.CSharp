using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Connected-layout queries for member headers and their child reductions.</summary>
internal static class MembersQueries
{
    internal static bool FitsAfterParameterChopping(
        FormatContext context,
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

    internal static bool FitsAfterDeclaratorSplits(
        FormatContext context,
        VariableDeclarationSyntax declaration,
        SyntaxNode host,
        uint indentCount
    )
    {
        if (declaration.Variables.Count > 1)
        {
            SyntaxToken comma = declaration.Variables.GetSeparator(0);

            if (context.OnSameLine(context.PreviousToken(comma), comma)
                && !context.IsMaxLineLengthExceeded(comma, host, indentCount, comma))
            {
                return true;
            }
        }

        return declaration.Variables.Count > 0
            && declaration.Variables[0].Initializer is { } initializer
            && context.FitsAfterValueSplit(initializer, host, declaration.GetFirstToken(), indentCount);
    }

    internal static bool JoinLoneEquals(FormatContext context, SyntaxNode host, EqualsValueClauseSyntax clause)
    {
        SyntaxToken equals = clause.EqualsToken;
        SyntaxToken preceding = context.PreviousToken(equals);

        return preceding.RawKind != 0
            && host.Span.Contains(preceding.Span)
            && !context.OnSameLine(equals, clause.Value)
            && context.JoinWhitespaceOnly(preceding, equals, InlineSeparator.Space);
    }

    internal static bool HasLineBreak(SyntaxTriviaList trivia) =>
        trivia.Any(static part => part.ToFullString().IndexOfAny(['\r', '\n']) >= 0);
}

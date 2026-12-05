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

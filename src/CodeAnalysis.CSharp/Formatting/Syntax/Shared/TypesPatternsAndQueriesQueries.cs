using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

internal static class TypesPatternsAndQueriesQueries
{
    /// <summary>Joins whitespace-only breaks immediately before list commas.</summary>
    internal static void JoinListCommas<TNode>(this FormatContext context, SeparatedSyntaxList<TNode> entries)
        where TNode : SyntaxNode
    {
        for (int index = 0; index < entries.SeparatorCount; index++)
        {
            _ = context.JoinWhitespaceOnly(entries[index], entries.GetSeparator(index), InlineSeparator.None);
        }
    }

    /// <summary>Gets the baseline shared with a query keyword or its following operand.</summary>
    internal static (SyntaxNodeOrToken Source, uint Offset) GetQueryClauseChildBaseline(
        this FormatContext context,
        SyntaxNodeOrToken child
    )
    {
        SyntaxToken first = FormatContext.FirstToken(child);

        return context.IsLineLeading(child)
            ? (context.GetLineLeadingToken(context.PreviousToken(first)), 1u)
            : (context.GetLineLeadingToken(first), 0u);
    }

    /// <summary>Tests whether a type provides the first header token of its enclosing statement or member.</summary>
    internal static bool StartsHost(this FormatContext context, SyntaxNode type)
    {
        SyntaxToken first = type.GetFirstToken();

        for (SyntaxNode? ancestor = type.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (FormatContext.GetFirstHeaderToken(ancestor) != first)
            {
                return false;
            }

            if (ancestor is StatementSyntax or MemberDeclarationSyntax)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tests the retained prefix after the following parameter list chops.</summary>
    internal static bool FitsAfterParameterChopping(
        this FormatContext context,
        ParameterListSyntax list,
        SyntaxNode host,
        SyntaxToken tokenOnLine,
        uint indentCount
    ) =>
        list.Parameters.Count > 0
        && !context.IsMultiline(list)
        && context.OnSameLine(tokenOnLine, list.OpenParenToken)
        && context.GetTrailingTrivia(list.OpenParenToken).All(
            static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia)
        )
        && !context.IsMaxLineLengthExceeded(tokenOnLine, host, indentCount, list.OpenParenToken);

    /// <summary>Tests a joined prefix using its structural indentation.</summary>
    internal static bool IsJoinedPrefixExceeded(
        this FormatContext context,
        SyntaxToken token,
        SyntaxToken last,
        uint indentCount
    )
    {
        long indentWidth = (long)indentCount * context.Options.IndentSize;

        return indentWidth >= context.Options.MaxLineLength
            || context.IsJoinedSyntaxWidthExceeded(
                context.GetLineLeadingToken(token),
                last,
                (uint)(context.Options.MaxLineLength - indentWidth)
            );
    }
}

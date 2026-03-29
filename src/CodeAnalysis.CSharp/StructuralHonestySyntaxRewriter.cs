using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

public sealed class StructuralHonestySyntaxRewriter : CSharpSyntaxRewriter
{
    private readonly int _maxLineLength;
    private readonly string _singleIndentation;
    private readonly SyntaxTrivia _newLine;
    private readonly CancellationToken _cancellationToken;

    public bool DoAnalysisOnly { get; set; }
    public bool ChangesRequired { get; set; }

    public StructuralHonestySyntaxRewriter(
        SyntaxNode root,
        FormattingOptions formattingOptions,
        CancellationToken cancellationToken
    )
    {
        _maxLineLength = formattingOptions.MaxLineLength;
        _singleIndentation = formattingOptions.GetSingleIndentation();
        _newLine = formattingOptions.CreateEndOfLineTrivia(root, cancellationToken);
        _cancellationToken = cancellationToken;
    }

    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        if (node is null)
        {
            return null;
        }

        // Analysis only needs to know whether at least one rewrite is required.
        // Once that is known we can stop traversing the rest of the tree.
        if (DoAnalysisOnly && ChangesRequired)
        {
            return node;
        }

        return base.Visit(node);
    }

    public override SyntaxToken VisitToken(SyntaxToken token)
    {
        // Keep the same short-circuit at token level so the analysis walk exits early everywhere.
        if (DoAnalysisOnly && ChangesRequired)
        {
            return token;
        }

        return token;
    }

    public override SyntaxNode? VisitEqualsValueClause(EqualsValueClauseSyntax node)
    {
        if (!CanRewriteEqualsValueClause(node))
        {
            return base.VisitEqualsValueClause(node);
        }

        // The value is always anchored one level deeper than the declaration line.
        string valueIndentation = node.GetLineIndentation(_cancellationToken) + _singleIndentation;
        bool valueStartsOnSameLineAsEquals =
            node.SyntaxTree.AreOnSameLine(
                node.EqualsToken.Span.End,
                node.Value.SpanStart,
                _cancellationToken
            );

        // Normalize the '=' trivia first so the value can be moved onto the canonical next line.
        SyntaxTriviaList rewrittenEqualsTrailingTrivia = node.EqualsToken.TrailingTrivia.NormalizeLineEndings(_newLine);
        if (valueStartsOnSameLineAsEquals)
        {
            rewrittenEqualsTrailingTrivia = rewrittenEqualsTrailingTrivia.AppendNewLine(_newLine);
        }

        // Same-line values only need a simple indentation replacement. Existing multiline values
        // need a fuller trivia rewrite so comments and inner indentation move consistently.
        SyntaxTriviaList rewrittenValueLeadingTrivia =
            valueStartsOnSameLineAsEquals
                ? node.Value.GetLeadingTrivia().NormalizeSameLineValueLeadingTrivia(valueIndentation)
                : (
                    ((SyntaxNodeOrToken)node.Value).ReformatLeadingTrivia(valueIndentation, _newLine, _cancellationToken)
                    ?? node.Value.GetLeadingTrivia()
                );

        bool equalsTrailingChanged = !node.EqualsToken.TrailingTrivia.HasSameContentAs(rewrittenEqualsTrailingTrivia);
        bool valueLeadingChanged = !node.Value.GetLeadingTrivia().HasSameContentAs(rewrittenValueLeadingTrivia);

        if (!equalsTrailingChanged && !valueLeadingChanged)
        {
            return base.VisitEqualsValueClause(node);
        }

        // Analyzer and fixer share this rewriter. Record the need for a change before deciding
        // whether this pass should only report or should also produce the rewritten syntax.
        ChangesRequired = true;

        if (DoAnalysisOnly)
        {
            return node;
        }

        EqualsValueClauseSyntax? result = (EqualsValueClauseSyntax?)base.VisitEqualsValueClause(node);

        if (result == null)
        {
            return null;
        }

        // Rewrite only the trivia pieces that actually changed so unrelated formatting is preserved.
        if (equalsTrailingChanged)
        {
            result = result.WithEqualsToken(result.EqualsToken.WithTrailingTrivia(rewrittenEqualsTrailingTrivia));
        }

        if (valueLeadingChanged)
        {
            result = result.WithValue(result.Value.WithLeadingTrivia(rewrittenValueLeadingTrivia));
        }

        return result;
    }

    public override SyntaxNode? VisitAwaitExpression(AwaitExpressionSyntax node)
    {
        if (!CanRewriteAwaitExpression(node))
        {
            return base.VisitAwaitExpression(node);
        }

        AwaitExpressionSyntax? result = (AwaitExpressionSyntax?)base.VisitAwaitExpression(node);

        if (result == null || !node.IsMultiline(_cancellationToken))
        {
            return result;
        }

        bool expressionStartsOnSameLineAsAwait =
            node.SyntaxTree.AreOnSameLine(
                node.AwaitKeyword.Span.End,
                node.Expression.SpanStart,
                _cancellationToken
            );

        if (expressionStartsOnSameLineAsAwait)
        {
            return result;
        }

        string expressionIndentation = node.GetLineIndentation(_cancellationToken) + _singleIndentation;
        SyntaxTriviaList rewrittenExpressionLeadingTrivia =
            ((SyntaxNodeOrToken)node.Expression).ReformatLeadingTrivia(expressionIndentation, _newLine, _cancellationToken)
            ?? node.Expression.GetLeadingTrivia();

        if (node.Expression.GetLeadingTrivia().HasSameContentAs(rewrittenExpressionLeadingTrivia))
        {
            return result;
        }

        ChangesRequired = true;

        if (DoAnalysisOnly)
        {
            return node;
        }

        return result.WithExpression(result.Expression.WithLeadingTrivia(rewrittenExpressionLeadingTrivia));
    }

    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        if (!CanRewriteInvocationExpression(node))
        {
            return base.VisitInvocationExpression(node);
        }

        return base.VisitInvocationExpression(node);
    }

    public override SyntaxNode? VisitArgumentList(ArgumentListSyntax node)
    {
        if (!CanRewriteArgumentList(node))
        {
            return base.VisitArgumentList(node);
        }

        ArgumentListSyntax? result = (ArgumentListSyntax?)base.VisitArgumentList(node);

        if (result == null)
        {
            return null;
        }

        string invocationIndentation = GetInvocationIndentation(node.Parent as InvocationExpressionSyntax);

        SyntaxTriviaList rewrittenOpenParenTrailingTrivia = RewriteOpenParenthesisTrailingTrivia(node);
        SyntaxTokenList separators = SyntaxFactory.TokenList(result.Arguments.GetSeparators());
        SyntaxTokenList rewrittenSeparators = RewriteArgumentSeparators(separators);
        SyntaxTriviaList rewrittenCloseParenLeadingTrivia = RewriteCloseParenthesisLeadingTrivia(node, invocationIndentation);

        bool openParenChanged = !node.OpenParenToken.TrailingTrivia.HasSameContentAs(rewrittenOpenParenTrailingTrivia);
        bool separatorsChanged = !AreSameTokenList(separators, rewrittenSeparators);
        bool closeParenChanged = !node.CloseParenToken.LeadingTrivia.HasSameContentAs(rewrittenCloseParenLeadingTrivia);

        if (!openParenChanged && !separatorsChanged && !closeParenChanged)
        {
            return result;
        }

        ChangesRequired = true;

        if (DoAnalysisOnly)
        {
            return node;
        }

        if (openParenChanged)
        {
            result = result.WithOpenParenToken(result.OpenParenToken.WithTrailingTrivia(rewrittenOpenParenTrailingTrivia));
        }

        if (separatorsChanged)
        {
            result = result.WithArguments(SyntaxFactory.SeparatedList(result.Arguments, rewrittenSeparators));
        }

        if (closeParenChanged)
        {
            result = result.WithCloseParenToken(result.CloseParenToken.WithLeadingTrivia(rewrittenCloseParenLeadingTrivia));
        }

        return result;
    }

    public override SyntaxNode? VisitArgument(ArgumentSyntax node)
    {
        if (!CanRewriteArgument(node))
        {
            return base.VisitArgument(node);
        }

        ArgumentSyntax? result = (ArgumentSyntax?)base.VisitArgument(node);

        if (result == null)
        {
            return null;
        }

        string argumentIndentation = GetArgumentIndentation(node);
        bool startsOnSameLineAsPreviousToken = node.SyntaxTree.AreOnSameLine(
            node.GetFirstToken().GetPreviousToken().Span.End,
            node.SpanStart,
            _cancellationToken
        );

        SyntaxTriviaList normalizedLeadingTrivia = node.GetLeadingTrivia().NormalizeLineEndings(_newLine);
        SyntaxTriviaList rewrittenLeadingTrivia =
            startsOnSameLineAsPreviousToken && normalizedLeadingTrivia.ContainsOnlyWhitespace()
                ? SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(argumentIndentation))
                : (((SyntaxNodeOrToken)node).ReformatLeadingTrivia(argumentIndentation, _newLine, _cancellationToken)
                    ?? normalizedLeadingTrivia);

        if (node.GetLeadingTrivia().HasSameContentAs(rewrittenLeadingTrivia))
        {
            return result;
        }

        ChangesRequired = true;

        if (DoAnalysisOnly)
        {
            return node;
        }

        return result.WithLeadingTrivia(rewrittenLeadingTrivia);
    }

    private bool CanRewriteEqualsValueClause(EqualsValueClauseSyntax node)
    {
        SyntaxToken previousToken = node.EqualsToken.GetPreviousToken();
        if (previousToken == default)
        {
            return false;
        }

        // Only support the family where the declaration and '=' stay together.
        // Leading-'=' layouts are intentionally deferred to a future slice.
        if (!node.SyntaxTree.AreOnSameLine(previousToken.Span.End, node.EqualsToken.SpanStart, _cancellationToken))
        {
            return false;
        }

        // Preprocessor directives are a hard safety boundary because moving trivia across them can
        // change compilation semantics.
        if (node.EqualsToken.LeadingTrivia.ContainsDirectiveTrivia()
            || node.EqualsToken.TrailingTrivia.ContainsDirectiveTrivia()
            || node.Value.GetLeadingTrivia().ContainsDirectiveTrivia()
            || node.Value.GetTrailingTrivia().ContainsDirectiveTrivia()
        )
        {
            return false;
        }

        bool valueStartsOnSameLineAsEquals =
            node.SyntaxTree.AreOnSameLine(
                node.EqualsToken.Span.End,
                node.Value.SpanStart,
                _cancellationToken
            );

        if (node.IsMultiline(_cancellationToken))
        {
            return !valueStartsOnSameLineAsEquals
                || node.Value.GetLeadingTrivia().ContainsOnlyWhitespace();
        }

        // Single-line clauses are expanded only when they overflow the configured width.
        return valueStartsOnSameLineAsEquals
            && node.Value.GetLeadingTrivia().ContainsOnlyWhitespace()
            && ShouldWrapSingleLine(node);
    }

    private bool CanRewriteAwaitExpression(AwaitExpressionSyntax node)
    {
        return node.Expression is InvocationExpressionSyntax invocationExpression
            && CanRewriteInvocationExpression(invocationExpression)
            && !ContainsDirectiveTrivia(node);
    }

    private bool CanRewriteInvocationExpression(InvocationExpressionSyntax node)
    {
        if (ContainsDirectiveTrivia(node)
            || node.Expression.IsMultiline(_cancellationToken)
            || IsInsideUnsupportedEqualsValueClause(node))
        {
            return false;
        }

        return ShouldRewriteInvocationMultiline(node);
    }

    private bool CanRewriteArgumentList(ArgumentListSyntax node)
        => node.Parent is InvocationExpressionSyntax invocationExpression
            && CanRewriteInvocationExpression(invocationExpression);

    private bool CanRewriteArgument(ArgumentSyntax node)
        => node.Parent is ArgumentListSyntax argumentList
            && CanRewriteArgumentList(argumentList);

    private bool ShouldRewriteInvocationMultiline(InvocationExpressionSyntax node)
        => node.IsMultiline(_cancellationToken)
            || (node.ArgumentList.Arguments.Count > 0 && ShouldWrapSingleLine(node));

    private string GetInvocationIndentation(InvocationExpressionSyntax? node)
    {
        if (node is null)
        {
            return string.Empty;
        }

        if (node.Parent is EqualsValueClauseSyntax equalsValueClause)
        {
            return equalsValueClause.GetLineIndentation(_cancellationToken) + _singleIndentation;
        }

        return node.GetLineIndentation(_cancellationToken);
    }

    private string GetArgumentIndentation(ArgumentSyntax node)
        => GetInvocationIndentation(node.Parent?.Parent as InvocationExpressionSyntax) + _singleIndentation;

    private bool IsInsideUnsupportedEqualsValueClause(SyntaxNode node)
    {
        for (SyntaxNode? current = node.Parent; current is not null; current = current.Parent)
        {
            if (current is EqualsValueClauseSyntax equalsValueClause)
            {
                return !CanRewriteEqualsValueClause(equalsValueClause);
            }
        }

        return false;
    }

    private SyntaxTriviaList RewriteOpenParenthesisTrailingTrivia(ArgumentListSyntax node)
    {
        SyntaxTriviaList rewrittenTrivia = node.OpenParenToken.TrailingTrivia.NormalizeLineEndings(_newLine);

        if (node.Arguments.Count == 0)
        {
            return rewrittenTrivia;
        }

        bool firstArgumentStartsOnSameLineAsOpenParenthesis = node.SyntaxTree.AreOnSameLine(
            node.OpenParenToken.Span.End,
            node.Arguments[0].SpanStart,
            _cancellationToken
        );

        if (firstArgumentStartsOnSameLineAsOpenParenthesis)
        {
            rewrittenTrivia = rewrittenTrivia.AppendNewLine(_newLine);
        }

        return rewrittenTrivia;
    }

    private SyntaxTokenList RewriteArgumentSeparators(SyntaxTokenList separators)
    {
        if (separators.Count == 0)
        {
            return separators;
        }

        List<SyntaxToken>? rewrittenSeparators = null;

        for (int index = 0; index < separators.Count; index++)
        {
            SyntaxToken separator = separators[index];
            SyntaxTriviaList rewrittenTrailingTrivia = separator.TrailingTrivia.NormalizeLineEndings(_newLine).AppendNewLine(_newLine);

            if (rewrittenSeparators is null)
            {
                if (separator.TrailingTrivia.HasSameContentAs(rewrittenTrailingTrivia))
                {
                    continue;
                }

                rewrittenSeparators = new List<SyntaxToken>(separators.Count);
                for (int previousIndex = 0; previousIndex < index; previousIndex++)
                {
                    rewrittenSeparators.Add(separators[previousIndex]);
                }
            }

            rewrittenSeparators.Add(separator.WithTrailingTrivia(rewrittenTrailingTrivia));
        }

        return rewrittenSeparators is null
            ? separators
            : SyntaxFactory.TokenList(rewrittenSeparators);
    }

    private SyntaxTriviaList RewriteCloseParenthesisLeadingTrivia(ArgumentListSyntax node, string invocationIndentation)
    {
        SyntaxTriviaList normalizedTrivia = node.CloseParenToken.LeadingTrivia.NormalizeLineEndings(_newLine);

        if (node.Arguments.Count == 0)
        {
            return ((SyntaxNodeOrToken)node.CloseParenToken).ReformatLeadingTrivia(
                       invocationIndentation,
                       invocationIndentation,
                       _newLine,
                       _cancellationToken
                   )
                ?? normalizedTrivia;
        }

        bool closeParenthesisStartsOnSameLineAsLastArgument = node.SyntaxTree.AreOnSameLine(
            node.Arguments[node.Arguments.Count - 1].Span.End,
            node.CloseParenToken.SpanStart,
            _cancellationToken
        );

        if (closeParenthesisStartsOnSameLineAsLastArgument)
        {
            return CreateIndentedLeadingTrivia(invocationIndentation);
        }

        return ((SyntaxNodeOrToken)node.CloseParenToken).ReformatLeadingTrivia(
                   invocationIndentation,
                   invocationIndentation,
                   _newLine,
                   _cancellationToken
               )
            ?? normalizedTrivia;
    }

    private SyntaxTriviaList CreateIndentedLeadingTrivia(string indentation)
        => indentation.Length == 0
            ? SyntaxFactory.TriviaList(_newLine)
            : SyntaxFactory.TriviaList(_newLine, SyntaxFactory.Whitespace(indentation));

    private bool AreSameTokenList(SyntaxTokenList left, SyntaxTokenList right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Count; index++)
        {
            SyntaxToken leftToken = left[index];
            SyntaxToken rightToken = right[index];

            if (leftToken.RawKind != rightToken.RawKind
                || !leftToken.LeadingTrivia.HasSameContentAs(rightToken.LeadingTrivia)
                || !leftToken.TrailingTrivia.HasSameContentAs(rightToken.TrailingTrivia))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ContainsDirectiveTrivia(SyntaxNode node)
        => node.DescendantTrivia(descendIntoTrivia: true).Any(static trivia => trivia.IsDirective);

    private bool ShouldWrapSingleLine(EqualsValueClauseSyntax node)
    {
        SyntaxTree syntaxTree = node.SyntaxTree;
        TextLine line = syntaxTree.GetText(_cancellationToken).Lines.GetLineFromPosition(node.SpanStart);
        return line.Span.Length > _maxLineLength;
    }

    private bool ShouldWrapSingleLine(InvocationExpressionSyntax node)
    {
        SyntaxTree syntaxTree = node.SyntaxTree;
        TextLine line = syntaxTree.GetText(_cancellationToken).Lines.GetLineFromPosition(node.SpanStart);
        return line.Span.Length > _maxLineLength;
    }
}

using System;
using System.Collections.Generic;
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

    private bool ShouldWrapSingleLine(EqualsValueClauseSyntax node)
    {
        SyntaxTree syntaxTree = node.SyntaxTree;
        TextLine line = syntaxTree.GetText(_cancellationToken).Lines.GetLineFromPosition(node.SpanStart);
        return line.Span.Length > _maxLineLength;
    }
}

using System;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal sealed class StructuralHonestySyntaxRewriter : CSharpSyntaxRewriter
{
    private readonly uint _maxLineLength;
    private readonly SyntaxTrivia _newLine;
    private readonly FormattingOptions _formattingOptions;
    private readonly CancellationToken _cancellationToken;
    private readonly StructuralHonestyIndentationWalker _indentationWalker;

    internal bool DoAnalysisOnly { get; set; }
    internal bool ChangesApplied { get; set; }

    internal StructuralHonestySyntaxRewriter(
        SyntaxNode root,
        FormattingOptions formattingOptions,
        CancellationToken cancellationToken
    )
    {
        _maxLineLength = formattingOptions.MaxLineLength;
        _newLine = formattingOptions.CreateEndOfLineTrivia(root, cancellationToken);
        _formattingOptions = formattingOptions;
        _cancellationToken = cancellationToken;

        _indentationWalker = new StructuralHonestyIndentationWalker(root, cancellationToken);
    }

    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        if (node is null)
        {
            return null;
        }

        // Analysis only needs to know whether at least one rewrite is required.
        // Once that is known we can stop traversing the rest of the tree.
        if (DoAnalysisOnly && ChangesApplied)
        {
            return node;
        }

        return base.Visit(node);
    }

    // Regardless of DoAnalysisOnly && ChangesApplied we don't go into trivia 
    public override SyntaxToken VisitToken(SyntaxToken token) => token;

    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        if (node.Body is not null)
        {
            BlockSyntax body = node.Body;

            bool multilineRequired =
                node.HasMultilineFullSpan(_cancellationToken)
                || body.HasChildrenOrComments(_cancellationToken)
                // Body can be on a separate line, or closing `;` can be on the next line,
                // so both body and node must be tested for max length
                || body.IsMaxLineLengthExceeded(_maxLineLength, _cancellationToken)
                || node.IsMaxLineLengthExceeded(_maxLineLength, _cancellationToken);

            // This expects to ensure canonical line placements for body parts
            if (multilineRequired)
            {
                (MethodDeclarationSyntax newNode, bool changed) = node.EnsureBodyOnNewLine(_newLine, _cancellationToken);
                if (changed)
                {
                    ChangesApplied = true;
                    node = newNode;
                }
            }

            // Here all new lines must be in places
            // Now needs to fix indentations.
            // Indentation logic must be applied even if there were no fixes for representation,
            // because the canonical line placement can be correct but indents can be wrong
            uint expectedIndentCount = _indentationWalker.GetIndentCount(body);

            SyntaxTriviaList openBraceLeadingTrivia = default;
            SyntaxTriviaList closeBraceLeadingTrivia = default;
            bool openBraceTriviaChanged = false;
            bool closeBraceTriviaChanged = false;

            body = node.Body ?? throw new InvalidOperationException();

            if (body.OpenBraceToken.IsLeading(_cancellationToken))
            {
                (openBraceLeadingTrivia, openBraceTriviaChanged) =
                    body.OpenBraceToken.ReformatLeadingTrivia(
                        _formattingOptions,
                        expectedIndentCount,
                        _newLine,
                        _cancellationToken
                    );
            }

            if (body.CloseBraceToken.IsLeading(_cancellationToken))
            {
                // It is visually better to see comments indented one more indent further for inner content
                // than close brace indent itself
                (closeBraceLeadingTrivia, closeBraceTriviaChanged) =
                    body.CloseBraceToken.ReformatLeadingTrivia(
                        _formattingOptions,
                        indentCount: expectedIndentCount + 1,
                        lastIndentCount: expectedIndentCount,
                        _newLine,
                        _cancellationToken
                    );
            }

            if (openBraceTriviaChanged || closeBraceTriviaChanged)
            {
                ChangesApplied = true;
                node =
                    node.WithBody(
                        body.Update(
                            body.OpenBraceToken.WithLeadingTrivia(openBraceLeadingTrivia),
                            body.Statements,
                            body.CloseBraceToken.WithLeadingTrivia(closeBraceLeadingTrivia)
                        )
                    );
            }

            // Here both canonical line placements and indentations must be fixes for 
        }
        else if (node.ExpressionBody is not null)
        {
            ArrowExpressionClauseSyntax expressionBody = node.ExpressionBody;

            bool leadingArrowToken = expressionBody.ArrowToken.IsLeading(_cancellationToken);

            bool expressionMustMove =
                !leadingArrowToken
                && (
                    node.HasMultilineFullSpan(_cancellationToken)
                    || expressionBody.HasMultilineFullSpan(_cancellationToken)
                    || expressionBody.Expression.IsMaxLineLengthExceeded(_maxLineLength, _cancellationToken)
                );

            // This expects to insert all missed new lines to match canonical representation for the case
            if (expressionMustMove)
            {
                (MethodDeclarationSyntax newNode, bool changed) =
                    node.EnsureExpressionBodyExpressionOnNewLine(_newLine, _cancellationToken);

                if (changed)
                {
                    ChangesApplied = true;
                    node = newNode;
                }
            }

            // Now needs to fix indentations
        }

        return base.VisitMethodDeclaration(node);
    }
}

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

        _indentationWalker = new StructuralHonestyIndentationWalker(cancellationToken);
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
        if (node.Body is null && node.ExpressionBody is null)
        {
            return base.VisitMethodDeclaration(node);
        }

        (SyntaxTriviaList leadingTrivia, bool leadingTriviaChanged) =
            node.ReformatLeadingTrivia(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken
            );

        if (leadingTriviaChanged)
        {
            MethodDeclarationSyntax newNode = node.WithLeadingTrivia(leadingTrivia);

            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
            ChangesApplied = true;
        }

        if (node.Body is not null)
        {
            BlockSyntax body = node.Body;

            bool multilineRequired =
                node.HasMultilineHeaderOrBody(_cancellationToken)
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
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
                    ChangesApplied = true;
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
                MethodDeclarationSyntax newNode =
                    node.WithBody(
                        body.Update(
                            body.OpenBraceToken.WithLeadingTrivia(openBraceLeadingTrivia),
                            body.Statements,
                            body.CloseBraceToken.WithLeadingTrivia(closeBraceLeadingTrivia)
                        )
                    );
                _indentationWalker.UpdateKey(node, newNode);
                node = newNode;
                ChangesApplied = true;
            }

            // Here both canonical line placements and indentations must be fixes for 
        }
        else if (node.ExpressionBody is not null)
        {
            ArrowExpressionClauseSyntax expressionBody = node.ExpressionBody;

            // Constraint or ParameterList
            SyntaxNode lastHeaderSyntaxNode = node.GetLastHeaderSyntaxNode();

            bool leadingArrowToken = expressionBody.ArrowToken.IsLeading(_cancellationToken);

            bool arrowMoveRequired =
                !leadingArrowToken
                && (
                    (
                        expressionBody.ArrowToken.HasLeadingTrivia
                        && expressionBody.ArrowToken.LeadingTrivia.Span.IsMultiline(
                            expressionBody.SyntaxTree,
                            _cancellationToken
                        )
                    )
                    || (
                        lastHeaderSyntaxNode.HasTrailingTrivia
                        && lastHeaderSyntaxNode.GetTrailingTrivia()
                            .Span.IsMultiline(
                                lastHeaderSyntaxNode.SyntaxTree,
                                _cancellationToken
                            )
                    )
                );

            if (arrowMoveRequired)
            {
                leadingArrowToken = true;
            }

            bool expressionMoveRequired =
                !leadingArrowToken
                && (
                    node.HasMultilineHeaderOrBody(_cancellationToken)
                    || expressionBody.Expression.IsMaxLineLengthExceeded(_maxLineLength, _cancellationToken)
                );

            // This expects to insert all missed new lines to match canonical representation for the case
            if (arrowMoveRequired)
            {
                (MethodDeclarationSyntax newNode, bool changed) =
                    node.EnsureExpressionBodyArrowOnNewLine(_newLine, _cancellationToken);

                if (changed)
                {
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
                    ChangesApplied = true;
                }
            }
            else if (expressionMoveRequired)
            {
                (MethodDeclarationSyntax newNode, bool changed) =
                    node.EnsureExpressionBodyExpressionOnNewLine(_newLine, _cancellationToken);

                if (changed)
                {
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
                    ChangesApplied = true;
                }
            }

            expressionBody = node.ExpressionBody ?? throw new InvalidOperationException();

            // Arrow position already established by this time, so it is safe to reuse the flag
            if (leadingArrowToken)
            {
                if (expressionBody.ArrowToken.HasTrailingTrivia)
                {
                    SyntaxTriviaList arrowTrailingTrivia = expressionBody.ArrowToken.TrailingTrivia;
                    if (
                        arrowTrailingTrivia.Count > 1
                        || !arrowTrailingTrivia[0].IsKind(SyntaxKind.WhitespaceTrivia)
                        || arrowTrailingTrivia[0].ToFullString() != " "
                    )
                    {
                        MethodDeclarationSyntax newNode =
                            node.WithExpressionBody(
                                expressionBody.Update(
                                    expressionBody.ArrowToken
                                        .WithLeadingTrivia(
                                            SyntaxFactory.TriviaList(
                                                expressionBody.ArrowToken.LeadingTrivia.ConcatTrivia(arrowTrailingTrivia, _newLine)
                                            )
                                        )
                                        .WithTrailingTrivia(
                                            SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(" "))
                                        ),
                                    expressionBody.Expression
                                )
                            );
                        _indentationWalker.UpdateKey(node, newNode);
                        node = newNode;
                        ChangesApplied = true;
                    }
                }
                else
                {
                    MethodDeclarationSyntax newNode =
                        node.WithExpressionBody(
                            expressionBody.WithArrowToken(
                                expressionBody.ArrowToken.WithTrailingTrivia(
                                    SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(" "))
                                )
                            )
                        );
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
                    ChangesApplied = true;
                }

                expressionBody = node.ExpressionBody ?? throw new InvalidOperationException();

                if (expressionBody.Expression.HasLeadingTrivia)
                {
                    SyntaxTriviaList expressionLeadingTrivia = expressionBody.Expression.GetLeadingTrivia();
                    if (
                        expressionLeadingTrivia.Count > 1
                        || !expressionLeadingTrivia[0].IsKind(SyntaxKind.WhitespaceTrivia)
                        || expressionLeadingTrivia[0].ToFullString() != " "
                    )
                    {
                        MethodDeclarationSyntax newNode =
                            node.WithExpressionBody(
                                expressionBody.Update(
                                    expressionBody.ArrowToken.WithLeadingTrivia(
                                        SyntaxFactory.TriviaList(
                                            expressionBody.ArrowToken.LeadingTrivia.ConcatTrivia(expressionLeadingTrivia, _newLine)
                                        )
                                    ),
                                    expressionBody.Expression.WithoutLeadingTrivia()
                                )
                            );
                        _indentationWalker.UpdateKey(node, newNode);
                        node = newNode;
                        ChangesApplied = true;
                    }
                }

                expressionBody = node.ExpressionBody ?? throw new InvalidOperationException();

                // For leading arrow we calculate indentation from the whole ExpressionBody that includes arrow token
                uint continuationIndentCount = _indentationWalker.GetIndentCount(expressionBody);

                (SyntaxTriviaList arrowLeadingTrivia, bool arrowTriviaChanged) =
                    expressionBody.ArrowToken.ReformatLeadingTrivia(
                        _formattingOptions,
                        continuationIndentCount,
                        _newLine,
                        _cancellationToken
                    );

                if (arrowTriviaChanged)
                {
                    MethodDeclarationSyntax newNode =
                        node.WithExpressionBody(
                            expressionBody.WithArrowToken(
                                expressionBody.ArrowToken.WithLeadingTrivia(arrowLeadingTrivia)
                            )
                        );
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
                    ChangesApplied = true;
                }
            }
            else if (expressionBody.Expression.IsLeading(_cancellationToken))
            {
                // For non-leading arrow we calculate indentation from the Expression of the ExpressionBody to not include arrow
                uint continuationIndentCount = _indentationWalker.GetIndentCount(expressionBody.Expression);

                (SyntaxTriviaList expressionLeadingTrivia, bool expressionTriviaChanged) =
                    expressionBody.Expression.ReformatLeadingTrivia(
                        _formattingOptions,
                        continuationIndentCount,
                        _newLine,
                        _cancellationToken
                    );

                if (expressionTriviaChanged)
                {
                    MethodDeclarationSyntax newNode =
                        node.WithExpressionBody(
                            expressionBody.WithExpression(
                                expressionBody.Expression.WithLeadingTrivia(expressionLeadingTrivia)
                            )
                        );
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
                    ChangesApplied = true;
                }
            }
        }

        return base.VisitMethodDeclaration(node);
    }
}

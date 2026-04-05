using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

public sealed class StructuralHonestySyntaxRewriter : CSharpSyntaxRewriter
{
    // Temporary
#pragma warning disable IDE0052
    private readonly int _maxLineLength;
    private readonly string _singleIndentation;
    private readonly SyntaxTrivia _newLine;
    private readonly CancellationToken _cancellationToken;
#pragma warning restore IDE0052

    public bool DoAnalysisOnly { get; set; }
    public bool ChangesApplied { get; set; }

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
        if (DoAnalysisOnly && ChangesApplied)
        {
            return node;
        }

        return base.Visit(node);
    }

    public override SyntaxToken VisitToken(SyntaxToken token)
    {
        // Keep the same short-circuit at token level so the analysis walk exits early everywhere.
        if (DoAnalysisOnly && ChangesApplied)
        {
            return token;
        }

        return token;
    }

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

            if (multilineRequired)
            {
                (MethodDeclarationSyntax newNode, bool changed) = node.EnsureBodyOnNewLine(_newLine, _cancellationToken);
                if (changed)
                {
                    ChangesApplied = true;
                    node = newNode;
                }
            }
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
        }

        return base.VisitMethodDeclaration(node);
    }
}

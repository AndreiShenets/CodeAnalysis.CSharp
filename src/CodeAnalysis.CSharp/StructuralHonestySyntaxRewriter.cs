using System;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal sealed class StructuralHonestySyntaxRewriter : CSharpSyntaxRewriter
{
    private readonly SyntaxTrivia _newLine;
    private readonly FormattingOptions _formattingOptions;
    private readonly CancellationToken _cancellationToken;
    private readonly StructuralHonestyIndentationWalker _indentationWalker;
    private MethodDeclarationSyntax? _methodContext;
    private SyntaxAnnotation? _blockWidthTarget;

    internal bool DoAnalysisOnly { get; set; }
    internal bool ChangesApplied { get; set; }

    internal StructuralHonestySyntaxRewriter(
        SyntaxNode root,
        FormattingOptions formattingOptions,
        CancellationToken cancellationToken,
        StructuralHonestyIndentationWalker? indentationWalker = null
    )
    {
        _newLine = formattingOptions.CreateEndOfLineTrivia(root, cancellationToken);
        _formattingOptions = formattingOptions;
        _cancellationToken = cancellationToken;

        _indentationWalker = indentationWalker ?? new StructuralHonestyIndentationWalker(cancellationToken);
    }

    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        if (node is null || node.ContainsDiagnostics)
        {
            return node;
        }

        if (_blockWidthTarget is not null && node.HasAnnotation(_blockWidthTarget))
        {
            return node;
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

    public override SyntaxNode? VisitBlock(BlockSyntax node)
    {
        (BlockSyntax normalized, bool changed) =
            node.ReformatInterior(_formattingOptions, _indentationWalker, _newLine, _cancellationToken);

        ChangesApplied |= changed;
        _indentationWalker.UpdateKey(node, normalized);

        if (_blockWidthTarget is null && normalized.IsCompactCommentOnly(_cancellationToken))
        {
            SyntaxNode widthNode;
            SyntaxNode contextNode;
            BlockSyntax widthBlock;
            SyntaxAnnotation? target = null;

            if (node.Parent is MethodDeclarationSyntax method)
            {
                contextNode = _methodContext ?? method;

                if (_methodContext is null)
                {
                    // Observe settled parent placement without diagnosing or applying host-only edits.
                    bool changesApplied = ChangesApplied;
                    method = ReformatMethod(method, (MethodDeclarationSyntax)contextNode);
                    ChangesApplied = changesApplied;
                }

                // Only a direct method body borrows method context; nested blocks retain their own host.
                MethodDeclarationSyntax widthMethod = method.WithBody(normalized.WithLeadingTrivia(method.Body!.GetLeadingTrivia()));
                _indentationWalker.UpdateKey(method, widthMethod);
                widthNode = widthMethod;
                widthBlock = widthMethod.Body!;
            }
            else
            {
                // Observe required ancestor boundaries and supported siblings before measuring.
                // The target remains untouched, and preview-only edits never escape this visit.
                SyntaxNode root = node;
                while (root.Parent is not null)
                {
                    root = root.Parent;
                }

                target = new();
                SyntaxNode annotatedRoot = root.ReplaceNode(node, normalized.WithAdditionalAnnotations(target));
                StructuralHonestySyntaxRewriter preview =
                    new(annotatedRoot, _formattingOptions, _cancellationToken, _indentationWalker)
                    {
                        _blockWidthTarget = target
                    };

                // A parent replacement may already be detached but retain a cached structural level.
                _indentationWalker.UpdateKey(root, annotatedRoot);
                widthNode = preview.Visit(annotatedRoot)!;
                _indentationWalker.UpdateKey(annotatedRoot, widthNode);
                widthBlock = widthNode.GetAnnotatedNodes(target).OfType<BlockSyntax>().Single();
                contextNode = root is MethodDeclarationSyntax ? _methodContext ?? root : root;
            }

            if (widthNode.IsMaxLineLengthExceeded(
                    _formattingOptions,
                    contextNode,
                    widthBlock.OpenBraceToken,
                    _cancellationToken
                )
            )
            {
                (BlockSyntax expanded, bool expandedChanged) =
                    widthBlock.ReformatInterior(_formattingOptions, _indentationWalker, _newLine, _cancellationToken, expandForWidth: true);

                // Borrow the settled baseline, but leave exterior placement with the actual parent.
                expanded = expanded.WithLeadingTrivia(normalized.GetLeadingTrivia());
                if (target is not null)
                {
                    expanded = expanded.WithoutAnnotations(target);
                }

                ChangesApplied |= expandedChanged;
                _indentationWalker.UpdateKey(widthBlock, expanded);
                normalized = expanded;
            }
        }

        return base.VisitBlock(normalized);
    }

    public override SyntaxNode? VisitParameterList(ParameterListSyntax node)
    {
        ParameterListSyntax contextNode = node;

        uint indentCount = _indentationWalker.GetIndentCount(node);

        (ParameterListSyntax normalized, bool changed) =
            node.Reformat(
                _formattingOptions,
                indentCount,
                false,
                _newLine,
                _cancellationToken
            );

        ChangesApplied |= changed;
        if (normalized.Parameters.Count > 0
            && normalized.IsMaxLineLengthExceeded(
                _formattingOptions,
                contextNode,
                normalized.OpenParenToken,
                _cancellationToken
            )
        )
        {
            (normalized, changed) =
                normalized.Reformat(
                    _formattingOptions,
                    indentCount,
                    true,
                    _newLine,
                    _cancellationToken
                );

            ChangesApplied |= changed;
        }

        _indentationWalker.UpdateKey(node, normalized);

        return base.VisitParameterList(normalized);
    }

    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        if (node.Body is null && node.ExpressionBody is null)
        {
            return base.VisitMethodDeclaration(node);
        }

        // Retain this visit's ancestor/sibling context when With* operations detach the method.
        MethodDeclarationSyntax contextNode = node;
        node = ReformatMethod(node, contextNode);

        MethodDeclarationSyntax? previousContext = _methodContext;
        _methodContext = contextNode;

        try
        {
            return base.VisitMethodDeclaration(node);
        }
        finally
        {
            _methodContext = previousContext;
        }
    }

    private MethodDeclarationSyntax ReformatMethod(MethodDeclarationSyntax node, MethodDeclarationSyntax contextNode)
    {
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

        node = ReformatMethodStructure(node, contextNode);
        node = ReformatMethodParameters(node, expandForWidth: false);
        node = ReformatMethodStructure(node, contextNode);
        return ReformatMethodWidth(node, contextNode);
    }

    private MethodDeclarationSyntax ReformatMethodStructure(
        MethodDeclarationSyntax node,
        MethodDeclarationSyntax contextNode,
        bool expandConstraintsForWidth = false
    )
    {
        (MethodDeclarationSyntax normalizedHeader, bool headerChanged) =
            node.ReformatHeader(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken,
                expandConstraintsForWidth
            );

        if (headerChanged)
        {
            _indentationWalker.UpdateKey(node, normalizedHeader);
            node = normalizedHeader;
            ChangesApplied = true;
        }

        if (node.Body is not null)
        {
            BlockSyntax body = node.Body;

            bool multilineRequired =
                node.HasMultilineHeaderOrBody(_cancellationToken)
                || body.HasChildrenOrComments(_cancellationToken);

            node = ReformatBodyBoundary(node, multilineRequired);

            // Width includes preserved inline spacing and the corrected structural indentation.
            if (!multilineRequired
                && node.IsMaxLineLengthExceeded(
                    _formattingOptions,
                    contextNode,
                    node.Body!.OpenBraceToken,
                    _cancellationToken
                )
            )
            {
                node = ReformatBodyBoundary(node, newLineRequired: true);
            }
        }
        else if (node.ExpressionBody is not null)
        {
            ArrowExpressionClauseSyntax expressionBody = node.ExpressionBody;

            // Constraint or ParameterList
            SyntaxNode lastHeaderSyntaxNode = node.GetLastHeaderSyntaxNode();

            bool leadingArrowToken = expressionBody.ArrowToken.IsLeading(_cancellationToken);
            bool expandedConstraintSection = node.HasExpandedConstraintSection(_cancellationToken);

            bool arrowMoveRequired =
                !leadingArrowToken
                && (
                    expandedConstraintSection
                    || (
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
                && node.HasMultilineHeaderOrBody(_cancellationToken);

            // The method places the clause before the clause normalizes its expression boundary.
            if (arrowMoveRequired)
            {
                (MethodDeclarationSyntax newNode, bool changed) =
                    node.ReformatExpressionBodyPlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        newLineRequired: true,
                        _newLine,
                        _cancellationToken
                    );

                if (changed)
                {
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
                    ChangesApplied = true;
                }
            }

            node = ReformatExpression(node, leadingArrowToken, expressionMoveRequired);
            node = ReformatExpressionBodyBoundary(node, newLineRequired: leadingArrowToken);

            (MethodDeclarationSyntax normalizedSemicolon, bool semicolonChanged) =
                node.ReformatSemicolonBoundary(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                );

            if (semicolonChanged)
            {
                _indentationWalker.UpdateKey(node, normalizedSemicolon);
                node = normalizedSemicolon;
                ChangesApplied = true;
            }

            // Measure after owned boundaries settle, including the semicolon and full-line comments.
            // A leading arrow already supplies the body continuation; never split its inline pair for width.
            if (!leadingArrowToken
                && node.IsMaxLineLengthExceeded(
                    _formattingOptions,
                    contextNode,
                    node.ExpressionBody!.Expression.GetFirstToken(),
                    _cancellationToken
                )
            )
            {
                node = ReformatExpression(node, leadingArrowToken: false, newLineRequired: true);
            }
        }

        return node;
    }

    private MethodDeclarationSyntax ReformatMethodWidth(
        MethodDeclarationSyntax node,
        MethodDeclarationSyntax contextNode
    )
    {
        // Only measure lines a remaining boundary can affect. An overlong delegated interior
        // must not force unrelated parts on fitting lines to wrap.
        if (node.ConstraintClauses.Count > 0
            && CanWrap(node, contextNode, node.ConstraintClauses[0].WhereKeyword)
        )
        {
            node = ReformatMethodStructure(node, contextNode, expandConstraintsForWidth: true);
        }

        // The list owns chopping. Settle its newly multiline header/body before testing
        // any boundary to its left, so name movement cannot bypass a sufficient chop.
        if (node.ParameterList.Parameters.Count > 0
            && node.IsMaxLineLengthExceeded(
                _formattingOptions,
                contextNode,
                node.ParameterList.OpenParenToken,
                _cancellationToken
            )
        )
        {
            node = ReformatMethodParameters(node, expandForWidth: true);
            node = ReformatMethodStructure(node, contextNode);
        }

        SyntaxToken name = node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;

        if (CanWrap(node, contextNode, name))
        {
            node =
                ApplyMethodResult(
                    node,
                    node.ReformatNamePlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        _newLine,
                        _cancellationToken
                    )
                );
            node = ReformatMethodStructure(node, contextNode);
            node = ReformatMethodParameters(node, expandForWidth: false);
        }

        if (node.Modifiers.Count > 0 && CanWrap(node, contextNode, node.ReturnType.GetFirstToken()))
        {
            node =
                ApplyMethodResult(
                    node,
                    node.ReformatReturnTypePlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        _newLine,
                        _cancellationToken
                    )
                );
            node = ReformatMethodStructure(node, contextNode);
            node = ReformatMethodParameters(node, expandForWidth: false);
        }

        return node;
    }

    private MethodDeclarationSyntax ReformatMethodParameters(MethodDeclarationSyntax node, bool expandForWidth)
    {
        (ParameterListSyntax parameters, bool changed) =
            node.ParameterList.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node.ParameterList),
                expandForWidth,
                _newLine,
                _cancellationToken
            );

        return ApplyMethodResult(node, (node.WithParameterList(parameters), changed));
    }

    private bool CanWrap(MethodDeclarationSyntax node, MethodDeclarationSyntax contextNode, SyntaxToken token) =>
        token.GetPreviousToken().Span.ConnectsOnTheSameLineWith(token.Span, node.SyntaxTree, _cancellationToken)
        && node.IsMaxLineLengthExceeded(_formattingOptions, contextNode, token, _cancellationToken);

    private MethodDeclarationSyntax ApplyMethodResult(
        MethodDeclarationSyntax node,
        (MethodDeclarationSyntax Node, bool Changed) result
    )
    {
        if (!result.Changed)
        {
            return node;
        }

        _indentationWalker.UpdateKey(node, result.Node);
        ChangesApplied = true;
        return result.Node;
    }

    private MethodDeclarationSyntax ReformatBodyBoundary(MethodDeclarationSyntax node, bool newLineRequired)
    {
        (MethodDeclarationSyntax newNode, bool changed) =
            node.ReformatBodyPlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                newLineRequired,
                _newLine,
                _cancellationToken
            );

        if (changed)
        {
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
            ChangesApplied = true;
        }

        BlockSyntax body = node.Body ?? throw new InvalidOperationException();

        (BlockSyntax newBody, bool bodyChanged) =
            body.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                newLineRequired,
                _newLine,
                _cancellationToken
            );

        if (bodyChanged)
        {
            newNode = node.WithBody(newBody);
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
            ChangesApplied = true;
        }

        return node;
    }

    private MethodDeclarationSyntax ReformatExpression(
        MethodDeclarationSyntax node,
        bool leadingArrowToken,
        bool newLineRequired
    )
    {
        (ArrowExpressionClauseSyntax newBody, bool changed) =
            node.ExpressionBody!.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node) + 1,
                leadingArrowToken,
                newLineRequired,
                _newLine,
                _cancellationToken
            );

        if (changed)
        {
            MethodDeclarationSyntax newNode = node.WithExpressionBody(newBody);

            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
            ChangesApplied = true;
        }

        return node;
    }

    private MethodDeclarationSyntax ReformatExpressionBodyBoundary(MethodDeclarationSyntax node, bool newLineRequired)
    {
        (MethodDeclarationSyntax newNode, bool changed) =
            node.ReformatExpressionBodyPlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                newLineRequired,
                _newLine,
                _cancellationToken
            );

        if (changed)
        {
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
            ChangesApplied = true;
        }

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new InvalidOperationException();

        (ArrowExpressionClauseSyntax newBody, bool bodyChanged) =
            body.ReformatPlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node) + 1,
                newLineRequired,
                _newLine,
                _cancellationToken
            );

        if (bodyChanged)
        {
            newNode = node.WithExpressionBody(newBody);
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
            ChangesApplied = true;
        }

        return node;
    }
}

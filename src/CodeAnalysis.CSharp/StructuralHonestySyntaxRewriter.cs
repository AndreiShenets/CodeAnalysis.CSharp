using System;
using System.Collections.Generic;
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
    private readonly Dictionary<SyntaxToken, SyntaxToken> _completedBlockBoundaries = [];
    private MethodDeclarationSyntax? _methodContext;

    internal bool DoAnalysisOnly { get; set; }
    internal bool ChangesApplied { get; set; }

    internal StructuralHonestySyntaxRewriter(
        SyntaxNode root,
        FormattingOptions formattingOptions,
        CancellationToken cancellationToken
    )
    {
        _newLine = formattingOptions.CreateEndOfLineTrivia(root, cancellationToken);
        _formattingOptions = formattingOptions;
        _cancellationToken = cancellationToken;

        _indentationWalker = new StructuralHonestyIndentationWalker(cancellationToken);
    }

    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        if (node is null || node.ContainsDiagnostics)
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

        if (normalized.IsCompactCommentOnly(_cancellationToken))
        {
            SyntaxNode widthNode;
            SyntaxNode contextNode;
            BlockSyntax widthBlock;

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
                (widthNode, contextNode, widthBlock) = GetBlockWidthContext(node, normalized);
            }

            if (widthNode.IsMaxLineLengthExceeded(
                    _formattingOptions,
                    contextNode,
                    widthBlock.OpenBraceToken,
                    _cancellationToken,
                    _completedBlockBoundaries
                )
            )
            {
                (BlockSyntax expanded, bool expandedChanged) =
                    widthBlock.ReformatInterior(_formattingOptions, _indentationWalker, _newLine, _cancellationToken, expandForWidth: true);

                // Borrow the settled baseline, but leave exterior placement with the actual parent.
                expanded = expanded.WithLeadingTrivia(normalized.GetLeadingTrivia()).WithTrailingTrivia(normalized.GetTrailingTrivia());
                ChangesApplied |= expandedChanged;
                _indentationWalker.UpdateKey(widthBlock, expanded);
                normalized = expanded;
            }
        }

        BlockSyntax result = (BlockSyntax)base.VisitBlock(normalized)!;
        if (!ReferenceEquals(node, result))
        {
            // A later sibling still sees the original immutable parent during base traversal.
            // Retain both sides of the completed closing boundary; its EOL can belong to either token.
            _completedBlockBoundaries[node.CloseBraceToken.GetPreviousToken()] = result.CloseBraceToken.GetPreviousToken();
            _completedBlockBoundaries[node.CloseBraceToken] = result.CloseBraceToken;
        }

        return result;
    }

    private (SyntaxNode Node, SyntaxNode Context, BlockSyntax Block) GetBlockWidthContext(BlockSyntax node, BlockSyntax normalized)
    {
        // Include the containing member: its placement can change baselines through nested blocks.
        // Unsupported intermediaries contribute only a direct parameter-list sibling, never a subtree visit.
        // Whitespace edits retain child order, so a direct-child path survives these replacements.
        List<int> path = [];
        SyntaxNode context = node;
        while (context.Parent is { } parent)
        {
            path.Insert(0, parent.ChildNodes().TakeWhile(child => child != context).Count());
            context = parent;
            if (context is MemberDeclarationSyntax or GlobalStatementSyntax)
            {
                break;
            }
        }

        List<SyntaxToken> completedBoundaries = [];
        for (SyntaxToken previous = node.OpenBraceToken.GetPreviousToken();
            previous.RawKind != 0 && previous.Span.ConnectsOnTheSameLineWith(node.OpenBraceToken.Span, node.SyntaxTree, _cancellationToken);
            previous = previous.GetPreviousToken())
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (context.FullSpan.Contains(previous.Span) && _completedBlockBoundaries.ContainsKey(previous))
            {
                completedBoundaries.Add(previous);
            }
        }

        SyntaxNode widthNode = context.ReplaceTokens(completedBoundaries, (original, _) => _completedBlockBoundaries[original]);
        _indentationWalker.UpdateKey(context, widthNode);
        Apply(GetPart(path.Count), normalized);
        SyntaxNode exterior = context is MethodDeclarationSyntax ? _methodContext ?? context : context;
        bool changesApplied = ChangesApplied;

        try
        {
            for (int depth = 0; depth < path.Count; depth++)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                SyntaxNode current = GetPart(depth);
                if (current is MethodDeclarationSyntax method)
                {
                    Apply(current, ReformatMethod(method, (MethodDeclarationSyntax)exterior));
                }
                else if (current is BlockSyntax block && GetPart(depth + 1) is StatementSyntax statement)
                {
                    Apply(
                        current,
                        block.ReformatInterior(
                            _formattingOptions, _indentationWalker, _newLine, _cancellationToken,
                            boundaryStatement: statement
                        ).Node
                    );
                }
                else if (current.ChildNodes().OfType<ParameterListSyntax>().FirstOrDefault() is { } parameters
                    && parameters.CloseParenToken.Span.ConnectsOnTheSameLineWith(
                        GetPart(path.Count).Span, current.SyntaxTree, _cancellationToken
                    )
                )
                {
                    uint indentation = _indentationWalker.GetIndentCount(parameters);
                    Apply(parameters, parameters.Reformat(_formattingOptions, indentation, false, _newLine, _cancellationToken).Node);
                    parameters = GetPart(depth).ChildNodes().OfType<ParameterListSyntax>().Single();
                    if (parameters.Parameters.Count > 0
                        && widthNode.IsMaxLineLengthExceeded(
                            _formattingOptions, exterior, parameters.OpenParenToken, _cancellationToken, _completedBlockBoundaries
                        )
                    )
                    {
                        Apply(parameters, parameters.Reformat(_formattingOptions, indentation, true, _newLine, _cancellationToken).Node);
                    }
                }
            }
        }
        finally
        {
            // Context observation must not diagnose or return another owner's edits.
            ChangesApplied = changesApplied;
        }

        return (widthNode, exterior, (BlockSyntax)GetPart(path.Count));

        // Resolves a node in the current width-observation snapshot using the captured child-index path.
        // Re-resolving after Apply avoids stale nodes; replacements must preserve the path's child ordering.
        // Input/result: depth 0 returns widthNode; path.Count returns the observed block in that snapshot.
        SyntaxNode GetPart(int depth)
        {
            SyntaxNode part = widthNode;
            for (int i = 0; i < depth; i++)
            {
                part = part.ChildNodes().ElementAt(path[i]);
            }

            return part;
        }

        // Replaces a node in the captured widthNode snapshot and transfers cached indentation for both
        // the replaced subtree and the new snapshot root. The snapshot is used only for width observation.
        // Input/result: replacing the target block makes GetPart(path.Count) resolve its updated version;
        // supplying the same node instance leaves both widthNode and the indentation cache unchanged.
        void Apply(SyntaxNode original, SyntaxNode replacement)
        {
            if (ReferenceEquals(original, replacement))
            {
                return;
            }

            _indentationWalker.UpdateKey(original, replacement);
            SyntaxNode result = widthNode.ReplaceNode(original, replacement);
            _indentationWalker.UpdateKey(widthNode, result);
            widthNode = result;
        }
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
            MethodDeclarationSyntax result = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
            if (!ReferenceEquals(contextNode, result) && contextNode.Body is { } originalBody && result.Body is { } body)
            {
                // Header/body placement can replace the method before its block is visited.
                // Later members still refer to the original method's closing boundary.
                _completedBlockBoundaries[originalBody.CloseBraceToken.GetPreviousToken()] = body.CloseBraceToken.GetPreviousToken();
                _completedBlockBoundaries[originalBody.CloseBraceToken] = body.CloseBraceToken;
            }

            return result;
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

            // Required child expansion affects placement, not the current syntax's multiline classification.
            bool childExpansionRequired =
                expressionBody.DescendantNodes().OfType<BlockSyntax>().Any(block => block.Statements.Count > 0);

            bool expressionMoveRequired =
                !leadingArrowToken
                && (node.HasMultilineHeaderOrBody(_cancellationToken) || childExpansionRequired);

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

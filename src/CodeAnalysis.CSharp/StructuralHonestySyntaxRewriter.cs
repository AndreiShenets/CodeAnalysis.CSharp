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

    /// <summary>
    /// Normalizes ref-type-owned boundaries using the internal parts' current structural indentation, then visits the type.
    /// Does not move the ref type itself or enable formatting of other ref-bearing syntax.
    /// </summary>
    /// <example>
    /// With default options, an unformatted property host keeps its exterior layout:
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     int value;
    ///     ref
    /// int P =&gt; ref value;
    /// }
    /// // After:
    /// class C
    /// {
    ///     int value;
    ///     ref
    ///         int P =&gt; ref value;
    /// }
    /// </code>
    /// </example>
    public override SyntaxNode? VisitRefType(RefTypeSyntax node)
    {
        (RefTypeSyntax normalized, bool changed) =
            node.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node.Type),
                _newLine,
                _cancellationToken
            );

        ChangesApplied |= changed;
        _indentationWalker.UpdateKey(node, normalized);

        // Ref normalization preserves these parts' structural levels: even comment-required moves
        // already follow an earlier code line. Transfer their context before visiting the detached result.
        _indentationWalker.UpdateKey(node.Type, normalized.Type);
        if (node.ReadOnlyKeyword.RawKind != 0)
        {
            _indentationWalker.UpdateKey(node.ReadOnlyKeyword, normalized.ReadOnlyKeyword);
        }

        return base.VisitRefType(normalized);
    }

    public override SyntaxNode? VisitBlock(BlockSyntax node)
    {
        (BlockSyntax normalized, bool changed) =
            node.ReformatInterior(_formattingOptions, _indentationWalker, _newLine, _cancellationToken);

        ChangesApplied |= changed;
        _indentationWalker.UpdateKey(node, normalized);

        if (normalized.IsCompactCommentOnly(_cancellationToken)
            && normalized.IsMaxLineLengthExceeded(_formattingOptions, normalized.OpenBraceToken, _cancellationToken)
        )
        {
            (BlockSyntax expanded, bool expandedChanged) =
                normalized.ReformatInterior(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken,
                    expandForWidth: true
                );

            ChangesApplied |= expandedChanged;
            _indentationWalker.UpdateKey(normalized, expanded);
            normalized = expanded;
        }

        return base.VisitBlock(normalized);
    }

    /// <summary>
    /// Normalizes list-owned boundaries after parent placement, preserving entry interiors.
    /// Method traversal completes its earlier width steps before visiting this child.
    /// </summary>
    /// <example>
    /// With default options and parent placement already established:
    /// <code><![CDATA[
    /// // Before:
    /// class C<T,
    /// U>
    /// { }
    /// // After:
    /// class C<
    ///     T,
    ///     U
    /// >
    /// { }
    /// ]]></code>
    /// </example>
    public override SyntaxNode? VisitTypeParameterList(TypeParameterListSyntax node)
    {
        uint indentCount = _indentationWalker.GetIndentCount(node);
        (TypeParameterListSyntax normalized, bool changed) =
            node.Reformat(_formattingOptions, indentCount, false, _newLine, _cancellationToken);

        ChangesApplied |= changed;
        if (normalized.LessThanToken.Span.ConnectsOnTheSameLineWith(
                normalized.GreaterThanToken.Span, normalized.SyntaxTree, _cancellationToken
            )
            && normalized.LessThanToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            (normalized, changed) =
                normalized.Reformat(_formattingOptions, indentCount, true, _newLine, _cancellationToken);

            ChangesApplied |= changed;
        }

        _indentationWalker.UpdateKey(node, normalized);
        return base.VisitTypeParameterList(normalized);
    }

    public override SyntaxNode? VisitParameterList(ParameterListSyntax node)
    {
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
            && normalized.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                normalized.CloseParenToken.Span,
                normalized.SyntaxTree,
                _cancellationToken
            )
            && normalized.OpenParenToken.IsMaxLineLengthExceeded(
                _formattingOptions,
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

    /// <summary>
    /// Formats method-owned placement before children, then reconciles attribute separation if their actual
    /// edits make the declaration multiline. Resulting body moves precede child indentation reconciliation.
    /// </summary>
    /// <example>
    /// With default options, child block expansion also requires attribute and expression placement:
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     [System.Obsolete] System.Action M() =&gt; () =&gt; { return; };
    /// }
    /// // After:
    /// class C
    /// {
    ///     [System.Obsolete]
    ///     System.Action M() =&gt;
    ///         () =&gt; {
    ///             return;
    ///         };
    /// }
    /// </code>
    /// </example>
    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        MethodDeclarationSyntax normalized = ReformatMethod(node);
        MethodDeclarationSyntax visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(normalized)!;

        // Reconcile only this owner's attribute boundary after actual child formatting, never a preview.
        _indentationWalker.UpdateKey(normalized, visited);

        // A child can make an initially single-line declaration multiline. Attribute separation is
        // decided after that first child visit; it does not itself need a second traversal. However,
        // the resulting method-body placement can change child indentation, requiring the revisit below.
        // For example, with default options:
        // Before:
        // class C
        // {
        //     [System.Obsolete] System.Action M() => () => { return; };
        // }
        // After the first child visit (intermediate):
        // class C
        // {
        //     [System.Obsolete] System.Action M() => () => {
        //         return;
        //     };
        // }
        // After attribute separation, method-body placement, and the second child visit:
        // class C
        // {
        //     [System.Obsolete]
        //     System.Action M() =>
        //         () => {
        //             return;
        //         };
        // }
        // Settle this within one code-fix application: the IDE reruns analysis after a fix,
        // but does not automatically apply another fix to finish the formatting.
        MethodDeclarationSyntax result = ReformatMethodAttributes(visited);
        if (ReferenceEquals(result, visited))
        {
            return visited;
        }

        // The child made this attributed declaration multiline. Settle the method's resulting
        // body placement, then let children resolve their indentation in that actual target layout.
        return base.VisitMethodDeclaration(ReformatMethodStructure(result));
    }

    /// <summary>
    /// Applies local-function-owned attribute separation before children and reconciles it after their actual edits.
    /// Keeps the statement baseline across replacement snapshots; other local-function placement stays untouched.
    /// </summary>
    public override SyntaxNode? VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
    {
        uint indentCount = _indentationWalker.GetIndentCount(node);
        (LocalFunctionStatementSyntax normalized, bool changed) =
            node.ReformatAttributePlacement(_formattingOptions, indentCount, _newLine, _cancellationToken);

        ChangesApplied |= changed;
        _indentationWalker.UpdateKey(node, normalized);
        LocalFunctionStatementSyntax visited = (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(normalized)!;
        _indentationWalker.UpdateKey(normalized, visited);

        (LocalFunctionStatementSyntax result, bool attributesChanged) =
            visited.ReformatAttributePlacement(_formattingOptions, indentCount, _newLine, _cancellationToken);

        ChangesApplied |= attributesChanged;
        _indentationWalker.UpdateKey(visited, result);
        return result;
    }

    /// <summary>
    /// Applies the method's attribute/header result and preserves its cached declaration baseline.
    /// </summary>
    private MethodDeclarationSyntax ReformatMethodAttributes(MethodDeclarationSyntax node) =>
        ApplyMethodResult(
            node,
            node.ReformatAttributePlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken
            )
        );

    /// <summary>
    /// Establishes method-owned placement, normalizes both lists and the ref-type child, then reconciles
    /// method structure before right-to-left width processing. Width sees actual child edits, not previews.
    /// </summary>
    /// <example>
    /// With max_line_length = 35, ref-comment normalization shortens the name's line before width fallbacks:
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     int value;
    ///     public ref /* result
    ///     comment has a long final line */ readonly int M() =&gt; ref value;
    /// }
    /// // After:
    /// class C
    /// {
    ///     int value;
    ///     public ref /* result
    ///     comment has a long final line */
    ///         readonly int M() =&gt;
    ///         ref value;
    /// }
    /// </code>
    /// </example>
    private MethodDeclarationSyntax ReformatMethod(MethodDeclarationSyntax node)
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

        node = ReformatMethodStructure(node);
        node = ReformatMethodTypeParameters(node, expandForWidth: false);
        node = ReformatMethodParameters(node, expandForWidth: false);
        node = ReformatMethodRefType(node);
        node = ReformatMethodStructure(node);
        return ReformatMethodWidth(node);
    }

    /// <summary>
    /// Applies the return child's own ref-type normalization after method placement and before width fallbacks.
    /// The method operation still owns only the child's exterior; underlying type interiors remain delegated.
    /// </summary>
    /// <example>
    /// A trailing multiline ref comment places readonly below its final line before method-name width is measured.
    /// With default indentation, the resulting readonly/int/name line may fit without moving the name:
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     ref /* result
    ///             explanation */ readonly int M() { throw new System.Exception(); }
    /// }
    /// // After this child operation alone:
    /// class C
    /// {
    ///     ref /* result
    ///             explanation */
    ///         readonly int M() { throw new System.Exception(); }
    /// }
    /// </code>
    /// </example>
    private MethodDeclarationSyntax ReformatMethodRefType(MethodDeclarationSyntax node)
    {
        if (node.ReturnType is not RefTypeSyntax refType)
        {
            return node;
        }

        (RefTypeSyntax normalized, bool changed) =
            refType.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(refType.Type),
                _newLine,
                _cancellationToken
            );

        return ApplyMethodResult(node, (node.WithReturnType(normalized), changed));
    }

    private MethodDeclarationSyntax ReformatMethodStructure(
        MethodDeclarationSyntax node,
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

        node = ReformatMethodAttributes(node);

        if (node.Body is not null)
        {
            BlockSyntax body = node.Body;

            bool multilineRequired =
                node.HasMultilineHeaderOrBody(_cancellationToken)
                || body.HasChildrenOrComments(_cancellationToken);

            node = ReformatBodyBoundary(node, multilineRequired);
            node = ReformatMethodAttributes(node);

            // Width includes preserved inline spacing and the corrected structural indentation.
            if (!multilineRequired
                && node.IsMaxLineLengthExceeded(
                    _formattingOptions,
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
            node = ReformatMethodAttributes(node);
            // A leading arrow already supplies the body continuation; never split its inline pair for width.
            if (!leadingArrowToken
                && node.IsMaxLineLengthExceeded(
                    _formattingOptions,
                    node.ExpressionBody!.Expression.GetFirstToken(),
                    _cancellationToken
                )
            )
            {
                node = ReformatExpression(node, leadingArrowToken: false, newLineRequired: true);
            }
        }
        else
        {
            node =
                ApplyMethodResult(
                    node,
                    node.ReformatSemicolonBoundary(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        _newLine,
                        _cancellationToken
                    )
                );
        }

        return ReformatMethodAttributes(node);
    }

    /// <summary>
    /// Applies remaining width steps after body placement: constraints, parameters, name, return type,
    /// then type parameters. Each step observes the current layout and retains earlier breaks.
    /// Child operations own list interiors; method structure and changed baselines settle between steps.
    /// </summary>
    /// <example>
    /// With max_line_length = 40 and body placement already established:
    /// <code><![CDATA[
    /// // Before:
    /// class C
    /// {
    ///     void M<TFirstParameterName, TSecondParameterName>()
    ///     { }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void
    ///         M<
    ///             TFirstParameterName,
    ///             TSecondParameterName
    ///         >()
    ///     { }
    /// }
    /// ]]></code>
    /// </example>
    private MethodDeclarationSyntax ReformatMethodWidth(MethodDeclarationSyntax node)
    {
        // Only measure lines a remaining boundary can affect. An overlong delegated interior
        // must not force unrelated parts on fitting lines to wrap.
        if (node.ConstraintClauses.Count > 0
            && CanWrap(node, node.ConstraintClauses[0].WhereKeyword)
        )
        {
            node = ReformatMethodStructure(node, expandConstraintsForWidth: true);
        }

        // The list owns chopping. Settle its newly multiline header/body before testing
        // any boundary to its left, so name movement cannot bypass a sufficient chop.
        if (node.ParameterList.Parameters.Count > 0
            && node.IsMaxLineLengthExceeded(
                _formattingOptions,
                node.ParameterList.OpenParenToken,
                _cancellationToken
            )
        )
        {
            node = ReformatMethodParameters(node, expandForWidth: true);
            node = ReformatMethodStructure(node);
        }

        SyntaxToken name = node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;

        if (CanWrap(node, name))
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
            node = ReformatMethodStructure(node);
            node = ReformatMethodTypeParameters(node, expandForWidth: false);
            node = ReformatMethodParameters(node, expandForWidth: false);
        }

        if (node.Modifiers.Count > 0 && CanWrap(node, node.ReturnType.GetFirstToken()))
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
            node = ReformatMethodStructure(node);
            node = ReformatMethodTypeParameters(node, expandForWidth: false);
            node = ReformatMethodParameters(node, expandForWidth: false);
        }

        if (node.TypeParameterList is { } typeParameters
            && typeParameters.LessThanToken.Span.ConnectsOnTheSameLineWith(
                typeParameters.GreaterThanToken.Span, node.SyntaxTree, _cancellationToken
            )
            && typeParameters.LessThanToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            // Generic splitting is last: retain earlier header moves and reconcile the
            // actual expanded child before visiting either list in its resulting context.
            node = ReformatMethodTypeParameters(node, expandForWidth: true);
            node = ReformatMethodStructure(node);
            node = ReformatMethodParameters(node, expandForWidth: false);
        }

        return node;
    }

    /// <summary>
    /// Requests list-owned normalization in the current method context; the method never edits entries.
    /// Width expansion is requested only after the method's earlier fallbacks have been exhausted.
    /// </summary>
    /// <example>
    /// With baseline 1 and default options, normalizing the child alone:
    /// <code><![CDATA[
    /// // Before:
    /// class C
    /// {
    ///     void M<T,
    /// U>() { }
    /// }
    /// // After (method structure is reconciled by the caller):
    /// class C
    /// {
    ///     void M<
    ///         T,
    ///         U
    ///     >() { }
    /// }
    /// ]]></code>
    /// </example>
    private MethodDeclarationSyntax ReformatMethodTypeParameters(MethodDeclarationSyntax node, bool expandForWidth)
    {
        if (node.TypeParameterList is not { } typeParameters)
        {
            return node;
        }

        (TypeParameterListSyntax normalized, bool changed) =
            typeParameters.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(typeParameters),
                expandForWidth,
                _newLine,
                _cancellationToken
            );

        return ApplyMethodResult(node, (node.WithTypeParameterList(normalized), changed));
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

    private bool CanWrap(MethodDeclarationSyntax node, SyntaxToken token) =>
        token.GetPreviousToken().Span.ConnectsOnTheSameLineWith(token.Span, node.SyntaxTree, _cancellationToken)
        && node.IsMaxLineLengthExceeded(_formattingOptions, token, _cancellationToken);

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

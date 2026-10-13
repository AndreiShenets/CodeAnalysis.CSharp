using System;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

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

    /// <summary>
    /// Establishes extension-owned section placement, then settles actual supported child/member formatting before
    /// section, clause, receiver-list and type-parameter-list width decisions. Other extension boundaries stay untouched.
    /// </summary>
    /// <example>With default options at declaration level 1:
    /// <code><![CDATA[
    /// // Before:
    ///     extension<T>(T value)
    /// where T : class
    ///     { }
    /// // After:
    ///     extension<T>(T value)
    ///         where T : class
    ///     { }
    /// ]]></code></example>
    public override SyntaxNode VisitExtensionBlockDeclaration(ExtensionBlockDeclarationSyntax node)
    {
        ExtensionBlockDeclarationSyntax normalized = ReformatExtensionStructure(node);
        ExtensionBlockDeclarationSyntax visited = VisitExtensionChildren(normalized);
        _indentationWalker.UpdateKey(normalized, visited);

        // Members can remove a suffix from the header's physical line. Measure the actual result,
        // not a preview or the original member layout; nested declarations retain their own width phases.
        ExtensionBlockDeclarationSyntax result = ReformatExtensionWidth(ReformatExtensionStructure(visited));
        return ReferenceEquals(result, visited) ? visited : VisitExtensionChildren(result);
    }

    /// <summary>
    /// Visits extension children without independent width decisions on its coordinated clauses and direct lists.
    /// Unsupported members retain their own boundaries; ordinary traversal still reaches supported descendants.
    /// </summary>
    /// <example>With max_line_length = 70, actual method placement removes section-width pressure:
    /// <code><![CDATA[
    /// // Before:
    ///     extension<T>(T value) where T : class { public void M() { return; } }
    /// // After:
    ///     extension<T>(T value) where T : class { public void M()
    ///     {
    ///         return;
    ///     } }
    /// ]]></code>
    /// The extension's section stays inline when the resulting header line fits.</example>
    private ExtensionBlockDeclarationSyntax VisitExtensionChildren(ExtensionBlockDeclarationSyntax node) =>
        node.ReplaceNodes(
            node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
            (child, _) => VisitDeclarationChild(child)
        );

    /// <summary>
    /// Applies clause-owned joins before shared section placement, then normalizes interiors at their placed baseline.
    /// Reconciles actual clause changes without editing opaque constraints or the final exterior edge.
    /// </summary>
    /// <example>At extension level 1 with default options:
    /// <code><![CDATA[
    /// // Before:
    ///     extension<T, U>((T, U) value) where T : class,
    /// new() where U : class { }
    /// // After:
    ///     extension<T, U>((T, U) value)
    ///         where T
    ///             : class,
    ///             new()
    ///         where U : class { }
    /// // Before (comment protects the colon/constraint boundary):
    ///     extension<T>(T value)
    ///         where T
    ///             : // guard
    ///             class { }
    /// // After (unchanged):
    ///     extension<T>(T value)
    ///         where T
    ///             : // guard
    ///             class { }
    /// ]]></code></example>
    private ExtensionBlockDeclarationSyntax ReformatExtensionStructure(
        ExtensionBlockDeclarationSyntax node,
        bool expandSectionForWidth = false
    )
    {
        bool joinsChanged = false;
        ExtensionBlockDeclarationSyntax joined =
            node.ReplaceNodes(
                node.ConstraintClauses,
                (clause, _) =>
                {
                    (TypeParameterConstraintClauseSyntax result, bool changed) =
                        clause.JoinFirstConstraint(_cancellationToken);
                    joinsChanged |= changed;
                    return result;
                }
            );

        node = ApplyExtensionResult(node, (joined, joinsChanged));
        node = ReformatExtensionSection(node, expandSectionForWidth);
        ExtensionBlockDeclarationSyntax normalized = ReformatExtensionConstraints(node, expandForWidth: false);
        if (!ReferenceEquals(node, normalized))
        {
            // Clause comment placement can introduce the first break. Settle the section before
            // resolving sibling interiors again; continuations never supply the section baseline.
            normalized = ReformatExtensionSection(normalized, expandForWidth: false);
            normalized = ReformatExtensionConstraints(normalized, expandForWidth: false);
        }

        return normalized;
    }

    /// <summary>Applies extension-owned section placement and transfers the declaration's cached structural baseline.</summary>
    private ExtensionBlockDeclarationSyntax ReformatExtensionSection(
        ExtensionBlockDeclarationSyntax node,
        bool expandForWidth
    ) =>
        ApplyExtensionResult(
            node,
            node.ReformatConstraintSection(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                expandForWidth,
                _newLine,
                _cancellationToken
            )
        );

    /// <summary>
    /// Applies section placement before right-to-left clause expansion, receiver chopping, and final generic splitting.
    /// Remeasures only the current lines each remaining step can shorten, retaining earlier breaks.
    /// </summary>
    /// <example>At max_line_length = 40, with default indentation, section placement alone suffices:
    /// <code><![CDATA[
    /// // Before:
    ///     extension<T>(T value) where T : class
    ///     { }
    /// // After:
    ///     extension<T>(T value)
    ///         where T : class
    ///     { }
    /// ]]></code></example>
    private ExtensionBlockDeclarationSyntax ReformatExtensionWidth(ExtensionBlockDeclarationSyntax node)
    {
        if (node.ConstraintClauses.Count > 0
            && node.ConstraintClauses[0]
                .WhereKeyword.GetPreviousToken()
                .Span.ConnectsOnTheSameLineWith(
                    node.ConstraintClauses[0].WhereKeyword.Span,
                    node.SyntaxTree,
                    _cancellationToken
                )
            && node.IsMaxLineLengthExceeded(
                _formattingOptions,
                node.ConstraintClauses[0].WhereKeyword,
                _cancellationToken
            )
        )
        {
            node = ReformatExtensionStructure(node, expandSectionForWidth: true);
        }

        node = ReformatExtensionConstraints(node, expandForWidth: true);

        if (node.ParameterList is { Parameters.Count: > 0 } receiver
            && node.IsMaxLineLengthExceeded(_formattingOptions, receiver.OpenParenToken, _cancellationToken)
        )
        {
            (ParameterListSyntax parameters, bool changed) =
                receiver.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(receiver),
                    true,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyExtensionResult(node, (node.WithParameterList(parameters), changed));
            node = ReformatExtensionStructure(node);
        }

        if (node.TypeParameterList is { } typeParameters
            && typeParameters.LessThanToken.Span
                .ConnectsOnTheSameLineWith(
                    typeParameters.GreaterThanToken.Span,
                    node.SyntaxTree,
                    _cancellationToken
                )
            && node.IsMaxLineLengthExceeded(_formattingOptions, typeParameters.LessThanToken, _cancellationToken)
        )
        {
            (TypeParameterListSyntax parameters, bool changed) =
                typeParameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(typeParameters),
                    true,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyExtensionResult(node, (node.WithTypeParameterList(parameters), changed));
            node = ReformatExtensionStructure(node);
        }

        return node;
    }

    /// <summary>
    /// Requests clause-owned interiors at the extension-established baseline; width requests run right to left.
    /// Actual expansion reconciles sibling starts before another clause's baseline or width is resolved.
    /// </summary>
    /// <example>With default options and clause baseline 2:
    /// <code><![CDATA[
    /// // Before:
    ///         where T : class,
    /// new()
    /// // After (clause interior only):
    ///         where T
    ///             : class,
    ///             new()
    /// ]]></code></example>
    private ExtensionBlockDeclarationSyntax ReformatExtensionConstraints(
        ExtensionBlockDeclarationSyntax node,
        bool expandForWidth
    )
    {
        for (int index = node.ConstraintClauses.Count - 1; index >= 0; index--)
        {
            TypeParameterConstraintClauseSyntax clause = node.ConstraintClauses[index];
            if (expandForWidth
                && (clause.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
                    || !node.IsMaxLineLengthExceeded(
                        _formattingOptions,
                        clause.WhereKeyword,
                        _cancellationToken
                    )
                )
            )
            {
                continue;
            }

            (TypeParameterConstraintClauseSyntax normalized, bool changed) =
                clause.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(clause),
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                );

            node =
                ApplyExtensionResult(
                    node,
                    (node.WithConstraintClauses(node.ConstraintClauses.Replace(clause, normalized)), changed)
                );

            if (changed && expandForWidth)
            {
                node = ReformatExtensionStructure(node);
            }
        }

        return node;
    }

    private ExtensionBlockDeclarationSyntax ApplyExtensionResult(
        ExtensionBlockDeclarationSyntax node,
        (ExtensionBlockDeclarationSyntax Node, bool Changed) result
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
    /// Settles constructor placement and ordered width steps, then reconciles actual child expansion in one application.
    /// Child operations retain their own boundaries, including leading-arrow expression joining.
    /// </summary>
    /// <example>With default options:
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     public
    /// C(int value) : base() { }
    /// }
    /// // After:
    /// class C
    /// {
    ///     public
    ///         C(int value)
    ///         : base()
    ///     { }
    /// }
    /// </code></example>
    public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
    {
        (SyntaxTriviaList leading, bool leadingChanged) =
            node.ReformatLeadingTrivia(
                _formattingOptions, _indentationWalker.GetIndentCount(node), _newLine, _cancellationToken);

        node = ApplyResult(node, (node.WithLeadingTrivia(leading), leadingChanged));
        node = ReformatConstructorStructure(node);

        // Measure only lines a remaining operation can shorten, in body/initializer/arguments/parameters/name order.
        // An unavoidable overlong child interior must not cause unrelated header wrapping.
        if (node.Initializer is { } initializer
            && !node.HasSeparatedInitializer(_cancellationToken)
            && node.IsMaxLineLengthExceeded(_formattingOptions, initializer.ColonToken, _cancellationToken)
        )
        {
            node =
                ApplyResult(
                    node,
                    node.ReformatInitializerPlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        true,
                        _newLine,
                        _cancellationToken
                    )
                );

            node = ReformatConstructorStructure(node);
        }

        if (node.Initializer is { ArgumentList.Arguments.Count: > 0 } currentInitializer
            && node.IsMaxLineLengthExceeded(
                _formattingOptions,
                currentInitializer.ArgumentList.OpenParenToken,
                _cancellationToken
            )
        )
        {
            node = ReformatConstructorArguments(node, true);
            node = ReformatConstructorStructure(node);
        }

        if (node.ParameterList.Parameters.Count > 0
            && node.IsMaxLineLengthExceeded(_formattingOptions, node.ParameterList.OpenParenToken, _cancellationToken)
        )
        {
            node = ReformatConstructorParameters(node, true);
            node = ReformatConstructorStructure(node);
        }

        if (node.Modifiers.Count > 0
            && node.Identifier.GetPreviousToken()
                .Span.ConnectsOnTheSameLineWith(
                    node.Identifier.Span,
                    node.SyntaxTree,
                    _cancellationToken
                )
            && node.IsMaxLineLengthExceeded(_formattingOptions, node.Identifier, _cancellationToken)
        )
        {
            node =
                ApplyResult(
                    node,
                    node.ReformatNamePlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        _newLine,
                        _cancellationToken
                    )
                );

            node = ReformatConstructorStructure(node);
            node = ReformatConstructorParameters(node, false);
        }

        ConstructorDeclarationSyntax visited = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
        _indentationWalker.UpdateKey(node, visited);
        ConstructorDeclarationSyntax result = ReformatConstructorStructure(visited);
        result = ReformatConstructorParameters(result, false);
        if (result.Initializer is not null)
        {
            result = ReformatConstructorArguments(result, false);
            result = ReformatConstructorStructure(result);
        }

        // Actual descendant expansion can change the header and list baselines. Revisit only after
        // applying those owned placements; this never previews or bulk-shifts child interiors.
        return ReferenceEquals(result, visited) ? visited : base.VisitConstructorDeclaration(result);
    }

    /// <summary>Requests the parameter list's own normalization after constructor placement.</summary>
    /// <example>After the constructor has placed its name at level 2, with four-space indentation:
    /// <code>
    /// // Before:
    ///     public
    ///         C(
    /// int value
    /// ) { }
    /// // After (parameter operation only):
    ///     public
    ///         C(
    ///             int value
    ///         ) { }
    /// </code></example>
    private ConstructorDeclarationSyntax ReformatConstructorParameters(ConstructorDeclarationSyntax node, bool expandForWidth)
    {
        (ParameterListSyntax parameters, bool changed) =
            node.ParameterList.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node.ParameterList),
                expandForWidth,
                _newLine, _cancellationToken
            );

        return ApplyResult(node, (node.WithParameterList(parameters), changed));
    }

    /// <summary>Requests list-owned argument normalization in the current placed initializer.</summary>
    /// <example>At initializer level 2, with four spaces and expandForWidth = true:
    /// <code>
    /// // Before:
    ///     C()
    ///         : base(value)
    ///     { }
    /// // After (argument operation only):
    ///     C()
    ///         : base(
    ///             value
    ///         )
    ///     { }
    /// </code>
    /// The caller must establish that level through actual constructor placement before this operation.</example>
    private ConstructorDeclarationSyntax ReformatConstructorArguments(ConstructorDeclarationSyntax node, bool expandForWidth)
    {
        ConstructorInitializerSyntax initializer = node.Initializer!;

        (ArgumentListSyntax arguments, bool changed) =
            initializer.ArgumentList.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(initializer.ArgumentList),
                expandForWidth,
                _newLine,
                _cancellationToken
            );

        return ApplyResult(node, (node.WithInitializer(initializer.WithArgumentList(arguments)), changed));
    }

    /// <summary>Reconciles actual header/initializer shape with constructor-owned body and attribute placement.</summary>
    /// <example>At declaration level 1 with default options:
    /// <code>
    /// // Before:
    ///     [System.Obsolete] C()
    ///         : base() { }
    /// // After:
    ///     [System.Obsolete]
    ///     C()
    ///         : base()
    ///     { }
    /// </code></example>
    private ConstructorDeclarationSyntax ReformatConstructorStructure(ConstructorDeclarationSyntax node)
    {
        node =
            ApplyResult(
                node,
                node.ReformatAttributePlacement(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                )
            );

        node =
            ApplyResult(
                node,
                node.ReformatHeader(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                )
            );

        node =
            ApplyResult(
                node,
                node.ReformatInitializerPlacement(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    false,
                    _newLine,
                    _cancellationToken
                )
            );

        if (node.Initializer is { } initializer)
        {
            (ConstructorInitializerSyntax normalized, bool changed) =
                initializer.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node) + 1,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyResult(node, (node.WithInitializer(normalized), changed));
        }

        if (node.Body is not null)
        {
            bool required =
                node.HasMultilineHeaderOrBody(_cancellationToken)
                || node.Body.HasChildrenOrComments(_cancellationToken)
                || node.IsMaxLineLengthExceeded(_formattingOptions, node.Body.OpenBraceToken, _cancellationToken);

            node =
                ApplyResult(
                    node,
                    node.ReformatBodyPlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        required,
                        _newLine,
                        _cancellationToken
                    )
                );

            (BlockSyntax body, bool changed) =
                node.Body!.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    required,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyResult(node, (node.WithBody(body), changed));
        }
        else
        {
            if (node.ExpressionBody is not null)
            {
                node = ReformatConstructorExpression(node);
            }

            node =
                ApplyResult(
                    node,
                    node.ReformatSemicolonBoundary(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        _newLine,
                        _cancellationToken
                    )
                );
        }

        node =
            ApplyResult(
                node,
                node.ReformatAttributePlacement(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                )
            );

        if (node.ExpressionBody is { } expression
            && !expression.ArrowToken.IsLeading(_cancellationToken)
            && node.IsMaxLineLengthExceeded(
                _formattingOptions,
                expression.Expression.GetFirstToken(),
                _cancellationToken
            )
        )
        {
            node = ReformatConstructorExpression(node, expandForWidth: true);
            node =
                ApplyResult(
                    node,
                    node.ReformatAttributePlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(node),
                        _newLine,
                        _cancellationToken
                    )
                );
        }

        return node;
    }

    /// <summary>Composes constructor clause placement and arrow-owned expression boundaries, including leading-arrow joining.</summary>
    /// <example>At declaration level 1 with default options:
    /// <code>
    /// // Before:
    ///     C()
    ///         : base() =&gt; // body
    ///     System.GC.KeepAlive(this);
    /// // After:
    ///     C()
    ///         : base()
    ///         =&gt; // body
    ///             System.GC.KeepAlive(this);
    /// </code></example>
    private ConstructorDeclarationSyntax ReformatConstructorExpression(ConstructorDeclarationSyntax node, bool expandForWidth = false)
    {
        ArrowExpressionClauseSyntax clause = node.ExpressionBody!;
        SyntaxNode header = node.GetLastHeaderSyntaxNode();
        bool leading =
            clause.ArrowToken.IsLeading(_cancellationToken)
            || node.HasSeparatedInitializer(_cancellationToken)
            || (clause.ArrowToken.HasLeadingTrivia
                && clause.ArrowToken.LeadingTrivia.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
            )
            || (header.HasTrailingTrivia
                && header.GetTrailingTrivia().Span.IsMultiline(node.SyntaxTree, _cancellationToken)
            );

        bool expressionBreak = !leading && (expandForWidth || node.HasMultilineHeaderOrBody(_cancellationToken));
        uint indent = _indentationWalker.GetIndentCount(node);

        node =
            ApplyResult(
                node,
                node.ReformatExpressionBodyPlacement(
                    _formattingOptions,
                    indent,
                    leading,
                    _newLine,
                    _cancellationToken
                )
            );

        (ArrowExpressionClauseSyntax placed, bool placementChanged) =
            node.ExpressionBody!.ReformatPlacement(
                _formattingOptions,
                indent + 1,
                leading,
                _newLine,
                _cancellationToken
            );

        node = ApplyResult(node, (node.WithExpressionBody(placed), placementChanged));

        (ArrowExpressionClauseSyntax normalized, bool changed) =
            node.ExpressionBody!.Reformat(
                _formattingOptions,
                indent + 1,
                leading,
                expressionBreak,
                _newLine,
                _cancellationToken
            );

        return ApplyResult(node, (node.WithExpressionBody(normalized), changed));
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
        if (normalized.LessThanToken
                .Span
                .ConnectsOnTheSameLineWith(
                    normalized.GreaterThanToken.Span,
                    normalized.SyntaxTree,
                    _cancellationToken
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

    /// <summary>
    /// Normalizes list-owned boundaries in the established opener context. Method/constructor width uses that
    /// declaration's current full lines, including its prefixes and suffixes but excluding neighboring declarations.
    /// Other hosts retain independent full-line measurement; no host placement is previewed here.
    /// </summary>
    /// <example>At max_line_length 30, this remains unchanged because M's own line fits:
    /// <code>
    /// class C
    /// {
    ///     void M(int value) { } int extraordinarilyLongField;
    /// }
    /// </code>
    /// An overlong attached comment on a bodyless declaration still contributes to list width.</example>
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
            && (
                normalized.Parent is MethodDeclarationSyntax or ConstructorDeclarationSyntax
                    ? normalized.Parent.IsMaxLineLengthExceeded(
                        _formattingOptions, normalized.OpenParenToken, _cancellationToken)
                    : normalized.OpenParenToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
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

    /// <summary>Normalizes initializer-owned boundaries while preserving its constructor's flat continuation baseline.</summary>
    /// <example>At declaration level 1 with default options:
    /// <code>
    /// // Before:
    ///     C() :
    /// base() { }
    /// // After (initializer operation only):
    ///     C() :
    ///         base() { }
    /// </code></example>
    public override SyntaxNode? VisitConstructorInitializer(ConstructorInitializerSyntax node)
    {
        if (node.Parent is not ConstructorDeclarationSyntax constructor)
        {
            return base.VisitConstructorInitializer(node);
        }

        (ConstructorInitializerSyntax normalized, bool changed) =
            node.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(constructor) + 1,
                _newLine,
                _cancellationToken
            );

        ChangesApplied |= changed;
        _indentationWalker.UpdateKey(node, normalized);
        _indentationWalker.UpdateKey(node.ThisOrBaseKeyword, normalized.ThisOrBaseKeyword);
        _indentationWalker.UpdateKey(node.ArgumentList, normalized.ArgumentList);
        return base.VisitConstructorInitializer(normalized);
    }

    /// <summary>
    /// Normalizes clause-owned boundaries across all hosts without traversing opaque constraints.
    /// Parent-owned starts and exterior trivia remain unchanged.
    /// </summary>
    /// <example>With default options and parent-established baseline 1:
    /// <code><![CDATA[
    /// // Before:
    /// class C<T>
    ///     where T : class,
    /// new()
    /// { }
    /// // After:
    /// class C<T>
    ///     where T
    ///         : class,
    ///         new()
    /// { }
    /// ]]></code></example>
    public override SyntaxNode? VisitTypeParameterConstraintClause(TypeParameterConstraintClauseSyntax node)
    {
        uint indentCount = _indentationWalker.GetIndentCount(node);

        (TypeParameterConstraintClauseSyntax normalized, bool changed) =
            node.Reformat(
                _formattingOptions,
                indentCount,
                false,
                _newLine,
                _cancellationToken
            );

        ChangesApplied |= changed;

        // A still-single-line unchanged clause retains its attached full-line context. Normalization
        // cannot join away the name/colon break, so changed clauses are multiline and need no width-only expansion.
        if (!normalized.Span.IsMultiline(normalized.SyntaxTree, _cancellationToken)
            && normalized.WhereKeyword.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            (normalized, changed) = normalized.Reformat(_formattingOptions, indentCount, true, _newLine, _cancellationToken);
            ChangesApplied |= changed;
        }

        _indentationWalker.UpdateKey(node, normalized);
        return normalized;
    }

    /// <summary>
    /// Formats list-owned boundaries in every host while preserving parent-owned placement and traversing children.
    /// Uses the actual constructor's bounded full-line context when available, matching constructor-requested width.
    /// Reconciles list expansion after actual descendant edits, then revisits children at their new baselines.
    /// </summary>
    /// <example>After constructor placement at level 1, with default options:
    /// <code>
    /// // Before:
    ///     C()
    ///         : base(
    /// a, b)
    ///     { }
    /// // After:
    ///     C()
    ///         : base(
    ///             a,
    ///             b
    ///         )
    ///     { }
    /// </code>
    /// The same list boundaries normalize in invocations and creation expressions; parent placement stays unchanged.</example>
    public override SyntaxNode? VisitArgumentList(ArgumentListSyntax node)
    {
        uint indent = _indentationWalker.GetIndentCount(node);
        (ArgumentListSyntax normalized, bool changed) =
            node.Reformat(_formattingOptions, indent, false, _newLine, _cancellationToken);

        ChangesApplied |= changed;
        if (normalized.Arguments.Count > 0
            && normalized.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                normalized.CloseParenToken.Span,
                normalized.SyntaxTree,
                _cancellationToken
            )
            && (
                normalized.Parent?.Parent is ConstructorDeclarationSyntax constructor
                    ? constructor.IsMaxLineLengthExceeded(
                        _formattingOptions,
                        normalized.OpenParenToken,
                        _cancellationToken
                    )
                    : normalized.OpenParenToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
            ))
        {
            (normalized, changed) =
                normalized.Reformat(_formattingOptions, indent, true, _newLine, _cancellationToken);

            ChangesApplied |= changed;
        }

        _indentationWalker.UpdateKey(node, normalized);
        ArgumentListSyntax visited = (ArgumentListSyntax)base.VisitArgumentList(normalized)!;
        _indentationWalker.UpdateKey(normalized, visited);

        // A nested list or block can introduce the list's first line break. Normalize this owner's
        // boundaries only after that edit, then let children resolve their resulting structural levels.
        (ArgumentListSyntax result, bool resultChanged) =
            visited.Reformat(_formattingOptions, indent, false, _newLine, _cancellationToken);

        ChangesApplied |= resultChanged;
        _indentationWalker.UpdateKey(visited, result);
        return resultChanged ? base.VisitArgumentList(result) : visited;
    }

    /// <summary>
    /// Places record-class and record-struct constraint sections without acquiring other record header/body rules.
    /// Completes supported children before width, then requests section, clause, positional-list, and generic-list steps.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// record C<T>
    /// where T : class;
    /// // After:
    /// record C<T>
    ///     where T : class;
    /// ]]></code></example>
    public override SyntaxNode VisitRecordDeclaration(RecordDeclarationSyntax node)
    {
        RecordDeclarationSyntax normalized = ReformatRecordStructure(node);
        _indentationWalker.UpdateKey(node, normalized);

        RecordDeclarationSyntax visited = VisitRecordChildren(normalized);
        _indentationWalker.UpdateKey(normalized, visited);

        // Actual member edits can remove shared-line width pressure. Complete them before
        // selecting section/list fallbacks, then reconcile the actual header shape.
        RecordDeclarationSyntax result = ReformatRecordStructure(visited);
        if (result.ConstraintClauses.Count > 0
            && result.ConstraintClauses[0]
                .WhereKeyword
                .IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            result = ReformatRecordStructure(result, expandForWidth: true);
        }

        result = ReformatRecordConstraints(result, expandForWidth: true);
        if (result.ParameterList is { Parameters.Count: > 0 } parameters
            && parameters.OpenParenToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            (ParameterListSyntax expanded, bool changed) =
                parameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(parameters),
                    true,
                    _newLine,
                    _cancellationToken
                );

            result = ApplyRecordResult(result, (result.WithParameterList(expanded), changed));
            result = ReformatRecordStructure(result);
        }

        if (result.TypeParameterList is { } typeParameters
            && typeParameters.LessThanToken.Span
                .ConnectsOnTheSameLineWith(
                    typeParameters.GreaterThanToken.Span,
                    result.SyntaxTree,
                    _cancellationToken
                )
            && typeParameters.LessThanToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            (TypeParameterListSyntax expanded, bool changed) =
                typeParameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(typeParameters),
                    true,
                    _newLine,
                    _cancellationToken
                );

            result = ApplyRecordResult(result, (result.WithTypeParameterList(expanded), changed));
            result = ReformatRecordStructure(result);
        }

        return ReferenceEquals(result, visited) ? visited : VisitRecordChildren(result);
    }

    /// <summary>
    /// Visits supported record children without repeating independent clause/list width decisions.
    /// Members and list-entry descendants still use ordinary traversal; unsupported interiors retain their layout.
    /// Reattaches actual child edits before subsequent width decisions, preserving the record's exterior context.
    /// </summary>
    /// <example>With default options, the record absorbs the method's correction:
    /// <code>
    /// // Before:
    /// record C { void M() { return; } }
    /// // After:
    /// record C { void M()
    /// {
    ///     return;
    /// } }
    /// </code>
    /// Record brace and member-start placement remain unchanged.</example>
    private RecordDeclarationSyntax VisitRecordChildren(RecordDeclarationSyntax node)
    {
        RecordDeclarationSyntax visited =
            node.ReplaceNodes(
                node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
                (child, _) => VisitDeclarationChild(child)
            );

        _indentationWalker.UpdateKey(node, visited);
        return RestoreContext(node, visited);
    }

    /// <summary>
    /// Applies clause-owned joins, record-owned section starts, then required clause normalization at settled baselines.
    /// Only these owners' boundaries change; other record header/body layout stays untouched.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// record C<T, U> where T : class,
    /// new() where U : class;
    /// // After:
    /// record C<T, U>
    ///     where T
    ///         : class,
    ///         new()
    ///     where U : class;
    /// ]]></code></example>
    /// <example>A comment protects the colon/constraint separation; required layout is already satisfied:
    /// <code><![CDATA[
    /// // Before:
    /// record C<T>
    ///     where T
    ///         : // constraint
    ///         class;
    /// // After (unchanged; the join reports Changed = false):
    /// record C<T>
    ///     where T
    ///         : // constraint
    ///         class;
    /// ]]></code></example>
    private RecordDeclarationSyntax ReformatRecordStructure(RecordDeclarationSyntax node, bool expandForWidth = false)
    {
        bool joinsChanged = false;
        RecordDeclarationSyntax joined =
            node.ReplaceNodes(
                node.ConstraintClauses,
                (clause, _) =>
                {
                    (TypeParameterConstraintClauseSyntax result, bool changed) = clause.JoinFirstConstraint(_cancellationToken);
                    joinsChanged |= changed;
                    return result;
                }
            );

        node = ApplyRecordResult(node, (joined, joinsChanged));
        node =
            ApplyRecordResult(
                node,
                node.ReformatConstraintSection(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.Identifier),
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                )
            );

        return ReformatRecordConstraints(node, expandForWidth: false);
    }

    /// <summary>
    /// Requests clause-owned normalization in the record-established context.
    /// Width expands eligible single-line clauses right to left, reconciling section starts after each actual change.
    /// Applied replacements retain their enclosing context, so each width check reads one current syntax snapshot.
    /// </summary>
    /// <example>With max_line_length 25 and section baseline 1:
    /// <code><![CDATA[
    /// // Before:
    /// record C<T>
    ///     where T : class, new();
    /// // After:
    /// record C<T>
    ///     where T
    ///         : class,
    ///         new();
    /// ]]></code></example>
    private RecordDeclarationSyntax ReformatRecordConstraints(
        RecordDeclarationSyntax node,
        bool expandForWidth
    )
    {
        for (int index = node.ConstraintClauses.Count - 1; index >= 0; index--)
        {
            TypeParameterConstraintClauseSyntax clause = node.ConstraintClauses[index];
            if (expandForWidth
                && (clause.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
                    || !clause.WhereKeyword.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
                )
            )
            {
                continue;
            }

            (TypeParameterConstraintClauseSyntax normalized, bool changed) =
                clause.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(clause),
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                );

            node =
                ApplyRecordResult(
                    node,
                    (node.WithConstraintClauses(node.ConstraintClauses.Replace(clause, normalized)), changed)
                );

            if (changed && expandForWidth)
            {
                node = ReformatRecordStructure(node);
            }
        }

        return node;
    }

    private RecordDeclarationSyntax ApplyRecordResult(
        RecordDeclarationSyntax node,
        (RecordDeclarationSyntax Node, bool Changed) result
    )
    {
        if (!result.Changed)
        {
            return node;
        }

        _indentationWalker.UpdateKey(node, result.Node);
        ChangesApplied = true;
        return RestoreContext(node, result.Node);
    }

    /// <summary>
    /// Reattaches an actual replacement at its original position before further formatting or full-line measurement.
    /// Preserves the replacement's cached indentation and current interiors; enclosing text is only retained as context.
    /// No ancestor formatter is invoked and no future formatting is predicted.
    /// </summary>
    /// <example>Reattaching the normalized Outer replacement before visiting Inner:
    /// <code><![CDATA[
    /// // Before (detached replacement):
    /// record Outer<T>
    ///     where T : class { record Inner<U> where U : class; }
    /// // After (same replacement in its original context):
    /// class Container { record Outer<T>
    ///     where T : class { record Inner<U> where U : class; } }
    /// ]]></code>
    /// Inner can now measure the actual containing suffix; only the returned replacement is subsequently applied.</example>
    private TNode RestoreContext<TNode>(TNode original, TNode replacement) where TNode : SyntaxNode
    {
        if (ReferenceEquals(original, replacement) || original.Parent is null)
        {
            return replacement;
        }

        // Position is stable outside the replacement. Account for any changed leading trivia
        // when locating its span in the temporary snapshot, without adding persistent annotations.
        TextSpan span =
            new(
                original.FullSpan.Start + replacement.SpanStart - replacement.FullSpan.Start,
                replacement.Span.Length
            );

        SyntaxNode root = original.SyntaxTree.GetRoot(_cancellationToken).ReplaceNode(original, replacement);
        TNode attached = (TNode)root.FindNode(span, getInnermostNodeForTie: true);
        _indentationWalker.UpdateKey(replacement, attached);
        return attached;
    }

    /// <summary>
    /// Formats method-owned placement before children, then reconciles attributes and body placement if their actual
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
    public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        MethodDeclarationSyntax normalized = ReformatMethod(node);
        MethodDeclarationSyntax visited = VisitMethodChildren(normalized);

        // Reconcile this owner's boundaries after actual child formatting, never a preview.
        _indentationWalker.UpdateKey(normalized, visited);

        // A child can make an initially single-line declaration multiline, with or without attributes.
        // The resulting method-body placement can change child indentation, requiring the revisit below.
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
        MethodDeclarationSyntax result = ReformatMethodWidth(ReformatMethodStructure(visited));
        if (ReferenceEquals(result, visited))
        {
            return visited;
        }

        // Let children resolve their indentation after the method's actual boundary changes.
        return VisitMethodChildren(result);
    }

    /// <summary>
    /// Visits method children without repeating the coordinated clauses' or lists' independent width decisions.
    /// List descendants, including attributes, still use ordinary traversal; nested declarations keep their own phases.
    /// </summary>
    /// <example>With max_line_length = 40, the method and its lists remain unchanged:
    /// <code><![CDATA[
    /// class C
    /// {
    ///     void M<T>() where T : class { } int exceptionallyLongAdjacentFieldName;
    /// }
    /// ]]></code>
    /// Width beyond the method's own terminator belongs to the containing declaration.</example>
    private MethodDeclarationSyntax VisitMethodChildren(MethodDeclarationSyntax node) =>
        node.ReplaceNodes(
            node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
            (child, _) => VisitDeclarationChild(child)
        );

    /// <summary>
    /// Normalizes a coordinated declaration's direct list without width expansion, then visits entries in preserved context.
    /// Reconciles list shape after actual descendant edits and revisits entries at their resulting baselines.
    /// Other children use ordinary visitors, so descendant formatting is not globally deferred.
    /// </summary>
    /// <example>After method placement, at list baseline 1 with default options:
    /// <code><![CDATA[
    /// // Before:
    ///     void M<T,
    /// U>() { }
    /// // After (list boundaries only):
    ///     void M<
    ///         T,
    ///         U
    ///     >() { }
    /// ]]></code></example>
    private SyntaxNode VisitDeclarationChild(SyntaxNode node)
    {
        if (DoAnalysisOnly && ChangesApplied)
        {
            return node;
        }

        return node switch
        {
            TypeParameterListSyntax typeParameters =>
                VisitDeclarationChild(
                    typeParameters,
                    current =>
                        current.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(current),
                            false,
                            _newLine,
                            _cancellationToken
                        ),
                    base.VisitTypeParameterList
                ),
            ParameterListSyntax parameters =>
                VisitDeclarationChild(
                    parameters,
                    current =>
                        current.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(current),
                            false,
                            _newLine,
                            _cancellationToken
                        ),
                    base.VisitParameterList
                ),
            _ => Visit(node)!
        };
    }

    /// <summary>
    /// Composes a list's required normalization and child traversal without an independent list-width pass.
    /// The supplied visitor preserves the list kind; actual descendant edits are reconciled before returning.
    /// </summary>
    /// <example>At max_line_length = 40, parameter normalization follows the default-value argument-list edit:
    /// <code><![CDATA[
    /// // Before:
    /// struct S(string value = nameof(System.String)) { public string Value = value; }
    /// // After:
    /// struct S(
    ///     string value = nameof(
    ///         System.String
    ///     )
    /// ) { public string Value = value; }
    /// ]]></code></example>
    private TNode VisitDeclarationChild<TNode>(
        TNode node,
        Func<TNode, (TNode Node, bool Changed)> normalize,
        Func<TNode, SyntaxNode?> visitChildren
    )
        where TNode : SyntaxNode
    {
        (TNode normalized, bool changed) = normalize(node);

        ChangesApplied |= changed;
        _indentationWalker.UpdateKey(node, normalized);
        TNode visited = (TNode)visitChildren(normalized)!;
        _indentationWalker.UpdateKey(normalized, visited);

        // A descendant can introduce the list's first break while shortening the opener line.
        // Settle required list shape independently of the host's later width fallback.
        (TNode result, bool resultChanged) = normalize(visited);

        ChangesApplied |= resultChanged;
        _indentationWalker.UpdateKey(visited, result);
        return resultChanged ? (TNode)visitChildren(result)! : visited;
    }

    /// <summary>
    /// Establishes delegate-owned clause starts before child formatting, preserving unrelated header and terminator layout.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// delegate void D<T>()
    /// where T : class;
    /// // After:
    /// delegate void D<T>()
    ///     where T : class;
    /// ]]></code></example>
    public override SyntaxNode VisitDelegateDeclaration(DelegateDeclarationSyntax node)
    {
        node = ReformatDelegateStructure(node);
        node = ReformatDelegateStructure(VisitDelegateChildren(node));
        DelegateDeclarationSyntax beforeWidth = node;

        if (node.ConstraintClauses.Count > 0
            && node.IsMaxLineLengthExceeded(
                _formattingOptions, node.ConstraintClauses[0].WhereKeyword, _cancellationToken
            )
        )
        {
            node = ReformatDelegateStructure(node, expandForWidth: true);
        }

        node = ReformatDelegateConstraints(node, expandForWidth: true);

        if (node.ParameterList.Parameters.Count > 0
            && !node.ParameterList.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
            && node.IsMaxLineLengthExceeded(
                _formattingOptions, node.ParameterList.OpenParenToken, _cancellationToken
            )
        )
        {
            (ParameterListSyntax parameters, bool changed) =
                node.ParameterList.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.ParameterList),
                    true,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyResult(node, (node.WithParameterList(parameters), changed));
            node = ReformatDelegateStructure(node);
        }

        if (node.TypeParameterList is { } typeParameters
            && !typeParameters.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
            && node.IsMaxLineLengthExceeded(
                _formattingOptions, typeParameters.LessThanToken, _cancellationToken
            )
        )
        {
            (TypeParameterListSyntax normalized, bool changed) =
                typeParameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(typeParameters),
                    true,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyResult(node, (node.WithTypeParameterList(normalized), changed));
            node = ReformatDelegateStructure(node);
        }

        return ReferenceEquals(node, beforeWidth)
            ? node
            : ReformatDelegateStructure(VisitDelegateChildren(node));
    }

    /// <summary>
    /// Visits supported descendants with direct-list width deferred, then reconciles actual list expansion.
    /// Revisited entries resolve any baseline changed by list placement; opaque constraints are excluded.
    /// </summary>
    /// <example>At max_line_length = 60 with default indentation:
    /// <code><![CDATA[
    /// // Before:
    /// delegate void D<T>(string value = nameof(System.String)) where T : class;
    /// // After (section placement remains caller-owned):
    /// delegate void D<T>(
    ///     string value = nameof(
    ///         System.String
    ///     )
    /// ) where T : class;
    /// ]]></code></example>
    private DelegateDeclarationSyntax VisitDelegateChildren(DelegateDeclarationSyntax node)
    {
        DelegateDeclarationSyntax visited =
            node.ReplaceNodes(
                node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
                (child, _) => VisitDeclarationChild(child)
            );

        _indentationWalker.UpdateKey(node, visited);
        // Descendant expansion can introduce the list's first break. Normalize its boundaries
        // before width and revisit entries only when their actual placement changed.
        DelegateDeclarationSyntax normalized = ReformatDelegateLists(visited);
        if (ReferenceEquals(normalized, visited))
        {
            return visited;
        }

        DelegateDeclarationSyntax result =
            normalized.ReplaceNodes(
                normalized.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
                (child, _) => VisitDeclarationChild(child)
            );

        _indentationWalker.UpdateKey(normalized, result);
        return result;
    }

    /// <summary>
    /// Normalizes required direct-list layout after descendant edits without requesting width expansion.
    /// Entry interiors and opener placement remain delegated; the caller reconciles constraint starts afterward.
    /// </summary>
    /// <example>With default options, after a child argument list has expanded:
    /// <code><![CDATA[
    /// // Before:
    /// delegate void D(string value = nameof(
    ///         System.String
    ///     ));
    /// // After:
    /// delegate void D(
    ///     string value = nameof(
    ///         System.String
    ///     )
    /// );
    /// ]]></code></example>
    private DelegateDeclarationSyntax ReformatDelegateLists(DelegateDeclarationSyntax node)
    {
        if (node.TypeParameterList is { } typeParameters)
        {
            (TypeParameterListSyntax normalized, bool changed) =
                typeParameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(typeParameters),
                    false,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyResult(node, (node.WithTypeParameterList(normalized), changed));
        }

        (ParameterListSyntax parameters, bool parametersChanged) =
            node.ParameterList.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node.ParameterList),
                false,
                _newLine,
                _cancellationToken
            );

        return ApplyResult(node, (node.WithParameterList(parameters), parametersChanged));
    }

    /// <summary>
    /// Settles clause joins and section starts before normalizing clause interiors at the resulting baselines.
    /// No other delegate header or terminator boundary is changed.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// delegate void D<T, U>() where T : class,
    /// new() where U : class;
    /// // After:
    /// delegate void D<T, U>()
    ///     where T
    ///         : class,
    ///         new()
    ///     where U : class;
    /// ]]></code></example>
    /// <example>With default options and section placement already established, the comment prevents
    /// JoinFirstConstraint from joining the guarded colon boundary; the result is unchanged:
    /// <code><![CDATA[
    /// // Before:
    /// delegate void D<T>()
    ///     where T
    ///         : // category
    ///         class;
    /// // After:
    /// delegate void D<T>()
    ///     where T
    ///         : // category
    ///         class;
    /// ]]></code></example>
    private DelegateDeclarationSyntax ReformatDelegateStructure(
        DelegateDeclarationSyntax node,
        bool expandForWidth = false
    )
    {
        bool joinsChanged = false;
        DelegateDeclarationSyntax joined =
            node.ReplaceNodes(
                node.ConstraintClauses,
                (clause, _) =>
                {
                    (TypeParameterConstraintClauseSyntax result, bool changed) =
                        clause.JoinFirstConstraint(_cancellationToken);
                    joinsChanged |= changed;
                    return result;
                }
            );

        node = ApplyResult(node, (joined, joinsChanged));
        node =
            ApplyResult(
                node,
                node.ReformatConstraintPlacement(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.Identifier),
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                )
            );

        return ReformatDelegateConstraints(node, expandForWidth: false);
    }

    /// <summary>
    /// Requests clause-owned normalization right to left at delegate-established baselines.
    /// Width expansion remeasures current full lines and reconciles section placement after each actual change.
    /// </summary>
    /// <example>At max_line_length = 40 with default indentation:
    /// <code><![CDATA[
    /// // Before:
    /// delegate void D<T>()
    ///     where T : class, System.IDisposable, new();
    /// // After:
    /// delegate void D<T>()
    ///     where T
    ///         : class,
    ///         System.IDisposable,
    ///         new();
    /// ]]></code></example>
    private DelegateDeclarationSyntax ReformatDelegateConstraints(
        DelegateDeclarationSyntax node,
        bool expandForWidth
    )
    {
        for (int index = node.ConstraintClauses.Count - 1; index >= 0; index--)
        {
            TypeParameterConstraintClauseSyntax clause = node.ConstraintClauses[index];
            if (expandForWidth
                && (clause.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
                    || !node.IsMaxLineLengthExceeded(
                        _formattingOptions, clause.WhereKeyword, _cancellationToken
                    )
                )
            )
            {
                continue;
            }

            (TypeParameterConstraintClauseSyntax normalized, bool changed) =
                clause.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(clause),
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                );

            node =
                ApplyResult(
                    node,
                    (
                        node.WithConstraintClauses(node.ConstraintClauses.Replace(clause, normalized)),
                        changed
                    )
                );

            if (changed && expandForWidth)
            {
                node = ReformatDelegateStructure(node);
            }
        }

        return node;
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
    /// Establishes the struct's section placement before child traversal and ordered width processing.
    /// Other struct boundaries remain unchanged; supported members and nested declarations retain their own visitors.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// struct S<T>
    /// where T : class { }
    /// // After:
    /// struct S<T>
    ///     where T : class { }
    /// ]]></code></example>
    public override SyntaxNode VisitStructDeclaration(StructDeclarationSyntax node)
    {
        StructDeclarationSyntax normalized = ReformatStructStructure(node);
        StructDeclarationSyntax visited = VisitStructChildren(normalized);
        _indentationWalker.UpdateKey(normalized, visited);

        // Member normalization may remove a shared-line suffix. Width must observe those actual edits,
        // not expand a section based on pressure which the composed fix has already removed.
        StructDeclarationSyntax result = ReformatStructWidth(ReformatStructStructure(visited));
        return ReferenceEquals(result, visited) ? visited : VisitStructChildren(result);
    }

    /// <summary>
    /// Traverses all non-clause direct children, deferring only the coordinated lists' independent width passes.
    /// Members and nested declarations retain ordinary visitors, including in unconstrained structs.
    /// </summary>
    /// <example>With default options, composed member formatting leaves the field exact:
    /// <code><![CDATA[
    /// // Before:
    /// struct S
    /// {
    ///   public int Field
    ///     ;
    ///     void M() { return; }
    /// }
    /// // After:
    /// struct S
    /// {
    ///   public int Field
    ///     ;
    ///     void M()
    ///     {
    ///         return;
    ///     }
    /// }
    /// ]]></code></example>
    private StructDeclarationSyntax VisitStructChildren(StructDeclarationSyntax node)
    {
        bool changed = false;
        StructDeclarationSyntax visited =
            node.ReplaceNodes(
                node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
                (child, _) =>
                {
                    SyntaxNode result = VisitDeclarationChild(child);
                    changed |= !ReferenceEquals(child, result);
                    return result;
                }
            );

        // ReplaceNodes can detach even unchanged syntax. Keep the attached snapshot until an actual edit.
        if (!changed)
        {
            return node;
        }

        StructDeclarationSyntax result = RestoreSurroundingContext(node, visited);
        _indentationWalker.UpdateKey(node, result);
        return result;
    }

    /// <summary>
    /// Applies clause-owned joins, section placement, then required interiors at the established sibling baseline.
    /// Reconciles actual clause changes before returning; other struct boundaries remain untouched.
    /// </summary>
    /// <example>At default indentation:
    /// <code><![CDATA[
    /// // Before:
    /// struct S<T, U> where T : class,
    /// new() where U : class { }
    /// // After:
    /// struct S<T, U>
    ///     where T
    ///         : class,
    ///         new()
    ///     where U : class { }
    /// ]]></code></example>
    /// <example>Clause-owned joining precedes section classification; already-established section placement stays unchanged:
    /// <code><![CDATA[
    /// // Before:
    /// struct S<T>
    ///     where T
    ///         :
    ///         class { }
    /// // After:
    /// struct S<T>
    ///     where T
    ///         : class { }
    /// ]]></code></example>
    /// <example>A trailing comment protects the colon/constraint break; joining and structure both remain unchanged:
    /// <code><![CDATA[
    /// // Before:
    /// struct S<T>
    ///     where T
    ///         : // category
    ///         class { }
    /// // After (unchanged):
    /// struct S<T>
    ///     where T
    ///         : // category
    ///         class { }
    /// ]]></code></example>
    private StructDeclarationSyntax ReformatStructStructure(StructDeclarationSyntax node, bool expandForWidth = false)
    {
        bool joinsChanged = false;
        StructDeclarationSyntax joined =
            node.ReplaceNodes(
                node.ConstraintClauses,
                (clause, _) =>
                {
                    (TypeParameterConstraintClauseSyntax result, bool changed) =
                        clause.JoinFirstConstraint(_cancellationToken);
                    joinsChanged |= changed;
                    return result;
                }
            );

        node = ApplyStructResult(node, (joined, joinsChanged));
        node = ReformatStructPlacement(node, expandForWidth);
        node = ReformatStructConstraints(node, false);
        node = ReformatStructPlacement(node, false);
        return ReformatStructConstraints(node, false);
    }

    private StructDeclarationSyntax ReformatStructPlacement(StructDeclarationSyntax node, bool expandForWidth) =>
        ApplyStructResult(
            node,
            node.ReformatConstraintPlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node.Identifier),
                expandForWidth,
                _newLine,
                _cancellationToken
            )
        );

    /// <summary>
    /// Requests the shared clause engine right to left; reconciles section placement after actual width expansion.
    /// Required normalization never expands for width, and constraint interiors remain opaque.
    /// </summary>
    /// <example>Required normalization with default options after the section is placed:
    /// <code><![CDATA[
    /// // Before:
    /// struct S<T, U>
    ///     where T : class,
    /// new()
    ///     where U : class { }
    /// // After (clause boundaries only):
    /// struct S<T, U>
    ///     where T
    ///         : class,
    ///         new()
    ///     where U : class { }
    /// ]]></code></example>
    private StructDeclarationSyntax ReformatStructConstraints(StructDeclarationSyntax node, bool expandForWidth)
    {
        for (int index = node.ConstraintClauses.Count - 1; index >= 0; index--)
        {
            TypeParameterConstraintClauseSyntax clause = node.ConstraintClauses[index];
            if (expandForWidth
                && (clause.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
                    || !clause.WhereKeyword.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
                )
            )
            {
                continue;
            }

            (TypeParameterConstraintClauseSyntax normalized, bool changed) =
                clause.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(clause),
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                );

            node =
                ApplyStructResult(
                    node,
                    (node.WithConstraintClauses(node.ConstraintClauses.Replace(clause, normalized)), changed)
                );
            if (changed && expandForWidth)
            {
                node = ReformatStructStructure(node);
            }
        }

        return node;
    }

    /// <summary>
    /// Applies section placement, rightmost clauses, primary-constructor parameters, then type parameters.
    /// Each fallback sees the current full line after required normalization and earlier steps; no other header/body breaks are introduced.
    /// </summary>
    /// <example>At max_line_length = 50:
    /// <code><![CDATA[
    /// // Before:
    /// struct S<T> where T : class, System.IDisposable, new() { }
    /// // After:
    /// struct S<T>
    ///     where T : class, System.IDisposable, new() { }
    /// ]]></code>
    /// Section placement suffices, leaving both clause interiors and the type-parameter list inline.</example>
    private StructDeclarationSyntax ReformatStructWidth(StructDeclarationSyntax node)
    {
        if (node.ConstraintClauses.Count > 0
            && node.ConstraintClauses[0]
                .WhereKeyword.GetPreviousToken()
                .Span.ConnectsOnTheSameLineWith(
                    node.ConstraintClauses[0].WhereKeyword.Span,
                    node.SyntaxTree,
                    _cancellationToken
                )
            && node.ConstraintClauses[0].WhereKeyword.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            node = ReformatStructStructure(node, true);
        }

        node = ReformatStructConstraints(node, true);
        if (node.ParameterList is { Parameters.Count: > 0 } parameters
            && parameters.OpenParenToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            (ParameterListSyntax normalized, bool changed) =
                parameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(parameters),
                    true,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyStructResult(node, (node.WithParameterList(normalized), changed));
            node = ReformatStructStructure(node);
        }

        if (node.TypeParameterList is { } typeParameters
            && !typeParameters.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
            && typeParameters.LessThanToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
        )
        {
            (TypeParameterListSyntax normalized, bool changed) =
                typeParameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(typeParameters),
                    true,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyStructResult(node, (node.WithTypeParameterList(normalized), changed));
            node = ReformatStructStructure(node);
        }

        return node;
    }

    private StructDeclarationSyntax ApplyStructResult(
        StructDeclarationSyntax node,
        (StructDeclarationSyntax Node, bool Changed) result
    )
    {
        if (!result.Changed)
        {
            return node;
        }

        ChangesApplied = true;
        StructDeclarationSyntax restored = RestoreSurroundingContext(node, result.Node);
        _indentationWalker.UpdateKey(node, restored);
        return restored;
    }

    /// <summary>
    /// Reattaches an actual replacement to the original syntax snapshot for current full-line observation.
    /// Surrounding tokens remain unchanged: this restores context, never formats ancestors or previews child edits.
    /// A parentless original has no surrounding context to restore.
    /// </summary>
    /// <example>
    /// With original = struct S and replacement containing the actual method edit below:
    /// <code><![CDATA[
    /// // Before (attached original):
    /// class Container { struct S { void M() { return; } } }
    /// // Before (detached replacement):
    /// struct S { void M()
    /// {
    ///     return;
    /// } }
    /// // After (returned struct's surrounding snapshot):
    /// class Container { struct S { void M()
    /// {
    ///     return;
    /// } } }
    /// ]]></code>
    /// The container prefix and suffix are available to token width queries; only the supplied struct changed.</example>
    private TNode RestoreSurroundingContext<TNode>(TNode original, TNode replacement) where TNode : SyntaxNode
    {
        if (original.Parent is null)
        {
            return replacement;
        }

        // A unique marker selects the replacement without relying on spans changed by its trivia edits.
        // Keep the annotation on the returned attached node: removing it would detach the node again.
        SyntaxAnnotation marker = new();
        SyntaxNode root = original.SyntaxTree.GetRoot(_cancellationToken);
        SyntaxNode updatedRoot = root.ReplaceNode(original, replacement.WithAdditionalAnnotations(marker));
        return (TNode)updatedRoot.GetAnnotatedNodes(marker).Single();
    }

    /// <summary>
    /// Applies the method's attribute/header result and preserves its cached declaration baseline.
    /// </summary>
    private MethodDeclarationSyntax ReformatMethodAttributes(MethodDeclarationSyntax node) =>
        ApplyResult(
            node,
            node.ReformatAttributePlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken
            )
        );

    /// <summary>
    /// Establishes method-owned placement, normalizes lists, clauses and the ref-type child, then reconciles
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

        return ApplyResult(node, (node.WithReturnType(normalized), changed));
    }

    /// <summary>
    /// Settles eligible clause joins, header/section placement, and clause normalization before body placement or width.
    /// Reconciles actual boundary changes to a stable baseline without rewriting opaque interiors.
    /// </summary>
    /// <example>With default options at declaration level 1:
    /// <code><![CDATA[
    /// // Before:
    ///     void M<T>() where T : class,
    /// new() { }
    /// // After:
    ///     void M<T>()
    ///         where T
    ///             : class,
    ///             new()
    ///     { }
    /// ]]></code></example>
    private MethodDeclarationSyntax ReformatMethodStructure(
        MethodDeclarationSyntax node,
        bool expandConstraintsForWidth = false
    )
    {
        node = ReformatMethodConstraintJoins(node);
        node =
            ApplyResult(
                node,
                node.ReformatHeader(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken,
                    expandConstraintsForWidth
                )
            );

        // Section classification already observes breaks inside clauses and their comments.
        // Normalize clause boundaries at the established baseline; clause formatting reapplies eligible joins.
        node = ReformatMethodConstraints(node, expandForWidth: false);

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
                ApplyResult(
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
    /// Applies remaining width steps after body placement: section, clause interiors, parameters, name, return type,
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

        node = ReformatMethodConstraints(node, expandForWidth: true);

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
                ApplyResult(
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
                ApplyResult(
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
            && node.IsMaxLineLengthExceeded(_formattingOptions, typeParameters.LessThanToken, _cancellationToken)
        )
        {
            // Generic splitting is last: retain earlier header moves and reconcile the
            // actual expanded child before visiting either list in its resulting context.
            node = ReformatMethodTypeParameters(node, expandForWidth: true);
            node = ReformatMethodStructure(node);
            node = ReformatMethodParameters(node, expandForWidth: false);
        }

        // Name/list movement can increase section indentation after the earlier clause-width pass.
        node = ReformatMethodConstraints(node, expandForWidth: false);
        return ReformatMethodConstraints(node, expandForWidth: true);
    }

    /// <summary>
    /// Requests clause-owned normalization at the current method-established baseline.
    /// Width requests run right to left and reconcile section/body placement before remeasurement.
    /// Constraint interiors remain opaque.
    /// </summary>
    /// <example>With section baseline 2 and default options:
    /// <code><![CDATA[
    /// // Before:
    ///     void M<T>()
    ///         where T : class,
    /// new()
    ///     { }
    /// // After (clause-owned boundaries only):
    ///     void M<T>()
    ///         where T
    ///             : class,
    ///             new()
    ///     { }
    /// ]]></code></example>
    private MethodDeclarationSyntax ReformatMethodConstraints(MethodDeclarationSyntax node, bool expandForWidth)
    {
        for (int index = node.ConstraintClauses.Count - 1; index >= 0; index--)
        {
            TypeParameterConstraintClauseSyntax clause = node.ConstraintClauses[index];
            if (expandForWidth
                && (clause.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
                    || !node.IsMaxLineLengthExceeded(_formattingOptions, clause.WhereKeyword, _cancellationToken)
                )
            )
            {
                continue;
            }

            (TypeParameterConstraintClauseSyntax normalized, bool changed) =
                clause.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(clause),
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                );

            node =
                ApplyResult(
                    node,
                    (node.WithConstraintClauses(node.ConstraintClauses.Replace(clause, normalized)), changed)
                );

            if (changed && expandForWidth)
            {
                node = ReformatMethodStructure(node);
            }
        }

        return node;
    }

    /// <summary>
    /// Applies each clause's eligible colon join in its current parent snapshot before section classification.
    /// Only clause-owned boundary edges change; host placement and cached declaration context are preserved.
    /// </summary>
    /// <example>With an already expanded section:
    /// <code><![CDATA[
    /// // Before:
    ///     void M<T>()
    ///         where T
    ///             :
    ///             class { }
    /// // After (joins only):
    ///     void M<T>()
    ///         where T
    ///             : class { }
    /// // Before:
    ///     void M<T>()
    ///         where T
    ///             : // guard
    ///             class { }
    /// // After (unchanged, Changed = false):
    ///     void M<T>()
    ///         where T
    ///             : // guard
    ///             class { }
    /// ]]></code>
    /// A comment between colon and class keeps that boundary separated.</example>
    private MethodDeclarationSyntax ReformatMethodConstraintJoins(MethodDeclarationSyntax node)
    {
        bool changed = false;
        MethodDeclarationSyntax normalized =
            node.ReplaceNodes(
                node.ConstraintClauses,
                (clause, _) =>
                {
                    (TypeParameterConstraintClauseSyntax joined, bool clauseChanged) = clause.JoinFirstConstraint(_cancellationToken);
                    changed |= clauseChanged;
                    return joined;
                }
            );

        return ApplyResult(node, (normalized, changed));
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

        return ApplyResult(node, (node.WithTypeParameterList(normalized), changed));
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

        return ApplyResult(node, (node.WithParameterList(parameters), changed));
    }

    private bool CanWrap(MethodDeclarationSyntax node, SyntaxToken token) =>
        token.GetPreviousToken().Span.ConnectsOnTheSameLineWith(token.Span, node.SyntaxTree, _cancellationToken)
        && node.IsMaxLineLengthExceeded(_formattingOptions, token, _cancellationToken);

    private TNode ApplyResult<TNode>(
        TNode node,
        (TNode Node, bool Changed) result
    )
        where TNode : SyntaxNode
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

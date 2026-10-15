using System;
using System.Collections.Immutable;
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
    private readonly FormattingChangeCollector? _changes;

    internal StructuralHonestySyntaxRewriter(
        SyntaxNode root,
        FormattingOptions formattingOptions,
        CancellationToken cancellationToken,
        FormattingChangeCollector? changes = null
    )
    {
        _newLine = formattingOptions.CreateEndOfLineTrivia(root, cancellationToken);
        _formattingOptions = formattingOptions;
        _cancellationToken = cancellationToken;
        _changes = changes;

        _indentationWalker = new StructuralHonestyIndentationWalker(cancellationToken, changes);
    }

    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        if (node is null || node.ContainsDiagnostics)
        {
            return node;
        }

        _cancellationToken.ThrowIfCancellationRequested();
        return base.Visit(node);
    }

    // Trivia changes are applied explicitly by their owning operations.
    public override SyntaxToken VisitToken(SyntaxToken token) => token;

    /// <summary>
    /// Records an actual owned edit and its decision inputs without changing formatting order.
    /// Child operations retain their identity even when their result replaces a containing declaration.
    /// </summary>
    /// <example>
    /// Expanding a lambda block records that block; subsequent list expansion explicitly observes its new shape.
    /// An independent struct-header edit is not connected merely because the block is inside the struct.
    /// </example>
    private TNode RecordChange<TNode>(
        TNode before,
        TNode after,
        bool changed,
        SyntaxNode? owner = null,
        ImmutableArray<int> causes = default,
        SyntaxNode? widthContext = null,
        SyntaxToken widthToken = default
    ) where TNode : SyntaxNode =>
        changed && _changes is not null
            ? _changes.Record(before, after, owner ?? before, _indentationWalker, causes, widthContext, widthToken)
            : after;

    private ImmutableArray<int> MultilineCauses(SyntaxNode node, SyntaxToken first = default, SyntaxToken last = default) =>
        _changes?.MultilineCauses(node, first, last) ?? [];

    /// <summary>Observes exactly the header/section span used by shared constraint-section expansion.</summary>
    /// <example>A newly split parameter list supplies a cause; an authored header break supplies an independent trigger.</example>
    private ImmutableArray<int> SectionCauses(SyntaxNode node, SyntaxList<TypeParameterConstraintClauseSyntax> clauses) =>
        clauses.Count is 0 or > 2 ? [] : MultilineCauses(node, FirstHeaderToken(node), clauses.Last().GetLastToken());

    /// <summary>Skips exterior attributes when identifying a declaration-shape observation's beginning.</summary>
    /// <example>For [System.Obsolete] public void M(), returns public, not the attribute's opening bracket.</example>
    private static SyntaxToken FirstHeaderToken(SyntaxNode node) => node switch
    {
        MethodDeclarationSyntax method => method.GetFirstHeaderToken(),
        ConstructorDeclarationSyntax constructor => constructor.GetFirstHeaderToken(),
        LocalFunctionStatementSyntax function => function.Modifiers.Count > 0 ? function.Modifiers[0] : function.ReturnType.GetFirstToken(),
        MemberDeclarationSyntax { AttributeLists.Count: > 0 } member => member.AttributeLists.Last().GetLastToken().GetNextToken(),
        _ => node.GetFirstToken()
    };

    /// <summary>
    /// Observes the section-start breaks that require a leading method arrow, rather than the whole declaration.
    /// An authored break in a return type does not make a newly expanded constraint section independent.
    /// </summary>
    private ImmutableArray<int> ExpandedSectionCauses(MethodDeclarationSyntax node) =>
        FormattingChangeCollector.Alternatives(
            node.ConstraintClauses
                .Where(clause => !clause.WhereKeyword.GetPreviousToken().Span.ConnectsOnTheSameLineWith(
                    clause.WhereKeyword.Span, node.SyntaxTree, _cancellationToken))
                .Select(clause => _changes?.PlacementCauses(clause.WhereKeyword) ?? [])
                .ToArray()
        );

    /// <summary>
    /// Keeps the independent alternatives of leading-arrow placement separate from newly established section placement.
    /// For example, an authored multiline header comment already requires a leading arrow even if a child later expands the section.
    /// </summary>
    private ImmutableArray<int> ArrowPlacementCauses(
        SyntaxNode declaration,
        ArrowExpressionClauseSyntax clause,
        SyntaxNode header,
        bool forced,
        ImmutableArray<int> forcedCauses
    )
    {
        if (_changes is null)
        {
            return [];
        }

        ImmutableArray<ImmutableArray<int>>.Builder alternatives = ImmutableArray.CreateBuilder<ImmutableArray<int>>();
        if (clause.ArrowToken.IsLeading(_cancellationToken))
        {
            alternatives.Add(_changes.PlacementCauses(clause.ArrowToken));
        }

        if (forced)
        {
            alternatives.Add(forcedCauses);
        }

        if ((clause.ArrowToken.HasLeadingTrivia && clause.ArrowToken.LeadingTrivia.Span.IsMultiline(declaration.SyntaxTree, _cancellationToken))
            || (header.HasTrailingTrivia && header.GetTrailingTrivia().Span.IsMultiline(declaration.SyntaxTree, _cancellationToken)))
        {
            alternatives.Add(MultilineCauses(declaration, header.GetLastToken(), clause.ArrowToken));
        }

        return FormattingChangeCollector.Alternatives(alternatives.ToArray());
    }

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

        normalized = RecordChange(node, normalized, changed);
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
    private ExtensionBlockDeclarationSyntax ReformatExtensionStructure(ExtensionBlockDeclarationSyntax node)
    {
        node = JoinConstraints(node, node.ConstraintClauses);
        node = ReformatExtensionSection(node);
        ExtensionBlockDeclarationSyntax normalized = NormalizeConstraintClauses(node);
        if (!ReferenceEquals(node, normalized))
        {
            // Clause comment placement can introduce the first break. Settle the section before
            // resolving sibling interiors again; continuations never supply the section baseline.
            normalized = ReformatExtensionSection(normalized);
            normalized = NormalizeConstraintClauses(normalized);
        }

        return normalized;
    }

    /// <summary>Applies extension-owned section placement and transfers the declaration's cached structural baseline.</summary>
    private ExtensionBlockDeclarationSyntax ReformatExtensionSection(ExtensionBlockDeclarationSyntax node) =>
        ApplyExtensionResult(
            node,
            node.ReformatConstraintSection(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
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
        node =
            VisitConstraintSection(
                node,
                node.ConstraintClauses,
                _indentationWalker.GetIndentCount(node) + 1,
                ReformatExtensionStructure
            );

        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatExtensionStructure(node);
        node = VisitChild(node, node.TypeParameterList, Visit);
        node = ReformatExtensionStructure(node);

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

        return ApplyResult(node, result, causes: SectionCauses(node, node.ConstraintClauses));
    }

    public override SyntaxNode? VisitBlock(BlockSyntax node)
    {
        (BlockSyntax normalized, bool changed) =
            node.ReformatInterior(_formattingOptions, _indentationWalker, _newLine, _cancellationToken);

        normalized = RecordChange(node, normalized, changed);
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

            expanded = RecordChange(normalized, expanded, expandedChanged, widthContext: normalized, widthToken: normalized.OpenBraceToken);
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
                    ),
                    widthContext: node,
                    widthToken: initializer.ColonToken
                );

            node = ReformatConstructorStructure(node);
        }

        node = VisitChild(node, node.Initializer?.ArgumentList, Visit);
        node = ReformatConstructorStructure(node);
        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatConstructorStructure(node);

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
                    ),
                    widthContext: node,
                    widthToken: node.Identifier
                );

            node = ReformatConstructorStructure(node);
            node = VisitChild(node, node.ParameterList, VisitDeclarationChild);
        }

        ConstructorDeclarationSyntax visited = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
        _indentationWalker.UpdateKey(node, visited);
        ConstructorDeclarationSyntax result = ReformatConstructorStructure(visited);
        result = VisitChild(result, result.ParameterList, VisitDeclarationChild);
        if (result.Initializer is not null)
        {
            result = VisitChild(result, result.Initializer.ArgumentList, VisitDeclarationChild);
            result = ReformatConstructorStructure(result);
        }

        // Actual descendant expansion can change the header and list baselines. Revisit only after
        // applying those owned placements; this never previews or bulk-shifts child interiors.
        return ReferenceEquals(result, visited) ? visited : base.VisitConstructorDeclaration(result);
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
                ),
                causes: MultilineCauses(node, node.GetFirstHeaderToken())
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
                ),
                causes: MultilineCauses(node, node.GetFirstHeaderToken(), node.Initializer?.GetLastToken() ?? node.ParameterList.GetLastToken())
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

            node = ApplyResult(node, (node.WithInitializer(normalized), changed), owner: initializer);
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
                    ),
                    causes: node.Body.HasChildrenOrComments(_cancellationToken) ? [] : MultilineCauses(node, node.GetFirstHeaderToken()),
                    widthContext: !node.HasMultilineHeaderOrBody(_cancellationToken) && !node.Body.HasChildrenOrComments(_cancellationToken) ? node : null,
                    widthToken: node.Body.OpenBraceToken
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
                ),
                causes: MultilineCauses(node, node.GetFirstHeaderToken())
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
        ImmutableArray<int> placementCauses =
            ArrowPlacementCauses(
                node,
                clause,
                header,
                node.HasSeparatedInitializer(_cancellationToken),
                node.Initializer is null ? [] : MultilineCauses(node, node.ParameterList.GetLastToken(), node.Initializer.ThisOrBaseKeyword)
            );

        node =
            ApplyResult(
                node,
                node.ReformatExpressionBodyPlacement(
                    _formattingOptions,
                    indent,
                    leading,
                    _newLine,
                    _cancellationToken
                ),
                causes: placementCauses
            );

        (ArrowExpressionClauseSyntax placed, bool placementChanged) =
            node.ExpressionBody!.ReformatPlacement(
                _formattingOptions,
                indent + 1,
                leading,
                _newLine,
                _cancellationToken
            );

        node = ApplyResult(node, (node.WithExpressionBody(placed), placementChanged), causes: _changes?.PlacementCauses(node.ExpressionBody!.ArrowToken) ?? []);

        (ArrowExpressionClauseSyntax normalized, bool changed) =
            node.ExpressionBody!.Reformat(
                _formattingOptions,
                indent + 1,
                leading,
                expressionBreak,
                _newLine,
                _cancellationToken
            );

        return ApplyResult(
            node,
            (node.WithExpressionBody(normalized), changed),
            owner: node.ExpressionBody,
            causes: leading ? _changes?.PlacementCauses(node.ExpressionBody!.ArrowToken) ?? [] : expressionBreak && !expandForWidth ? MultilineCauses(node, node.GetFirstHeaderToken()) : [],
            widthContext: expandForWidth ? node : null,
            widthToken: node.ExpressionBody!.Expression.GetFirstToken()
        );
    }

    /// <summary>
    /// Normalizes list-owned boundaries after parent placement, preserving entry interiors.
    /// Hosts complete earlier width steps before visiting this child; width stays within the current declaration.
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

        normalized = RecordChange(node, normalized, changed, causes: MultilineCauses(node));
        // Required normalization preserves single-line lists, so their original token still identifies the current host line.
        if (normalized.LessThanToken
                .Span
                .ConnectsOnTheSameLineWith(
                    normalized.GreaterThanToken.Span,
                    normalized.SyntaxTree,
                    _cancellationToken
                )
            && (node.Parent ?? node).IsMaxLineLengthExceeded(_formattingOptions, node.LessThanToken, _cancellationToken)
        )
        {
            (normalized, changed) =
                normalized.Reformat(_formattingOptions, indentCount, true, _newLine, _cancellationToken);

            normalized = RecordChange(node, normalized, changed, widthContext: node.Parent ?? node, widthToken: node.LessThanToken);
        }

        _indentationWalker.UpdateKey(node, normalized);
        return base.VisitTypeParameterList(normalized);
    }

    /// <summary>
    /// Normalizes list-owned boundaries in the established opener context. Direct declaration hosts supply bounded
    /// current lines; other hosts retain independent full-line measurement. Hosts select when this width step runs.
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

        normalized = RecordChange(node, normalized, changed, causes: MultilineCauses(node));
        if (normalized.Parameters.Count > 0
            && normalized.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                normalized.CloseParenToken.Span,
                normalized.SyntaxTree,
                _cancellationToken
            )
            && (
                node.Parent is MemberDeclarationSyntax or LocalFunctionStatementSyntax
                    ? node.Parent.IsMaxLineLengthExceeded(
                        _formattingOptions, node.OpenParenToken, _cancellationToken)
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

            normalized = RecordChange(node, normalized, changed, widthContext: node.Parent ?? node, widthToken: node.OpenParenToken);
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

        normalized = RecordChange(node, normalized, changed);
        _indentationWalker.UpdateKey(node, normalized);
        _indentationWalker.UpdateKey(node.ThisOrBaseKeyword, normalized.ThisOrBaseKeyword);
        _indentationWalker.UpdateKey(node.ArgumentList, normalized.ArgumentList);
        return base.VisitConstructorInitializer(normalized);
    }

    /// <summary>
    /// Normalizes clause-owned boundaries across all hosts without traversing opaque constraints.
    /// Parent-owned starts and exterior trivia remain unchanged.
    /// The host settles section placement and earlier width steps before visiting its clauses.
    /// Each clause checks its own current line within the direct host's measurement bounds.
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
        TypeParameterConstraintClauseSyntax normalized = NormalizeConstraintClause(node);

        // Required normalization cannot turn a multiline clause into a single-line clause.
        // A remaining single-line clause therefore uses its unchanged token in the current host snapshot.
        if (!normalized.Span.IsMultiline(normalized.SyntaxTree, _cancellationToken)
            && (node.Parent ?? node).IsMaxLineLengthExceeded(_formattingOptions, node.WhereKeyword, _cancellationToken)
        )
        {
            (normalized, bool changed) =
                normalized.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    true,
                    _newLine,
                    _cancellationToken
                );

            normalized = RecordChange(node, normalized, changed, widthContext: node.Parent ?? node, widthToken: node.WhereKeyword);
        }

        _indentationWalker.UpdateKey(node, normalized);
        return normalized;
    }

    /// <summary>
    /// Applies required clause layout before the host decides section/body placement, without a width fallback.
    /// Preserves clause starts, exterior trivia, and opaque interiors; the ordinary visitor owns width decisions.
    /// </summary>
    /// <example>At clause baseline 1 with default options:
    /// <code><![CDATA[
    /// // Before:
    /// record R<T>
    ///     where T : class,
    /// new();
    /// // After:
    /// record R<T>
    ///     where T
    ///         : class,
    ///         new();
    /// // Before (comment protects the colon join):
    /// record R<T>
    ///     where T
    ///         : // guard
    ///         class;
    /// // After (unchanged):
    /// record R<T>
    ///     where T
    ///         : // guard
    ///         class;
    /// ]]></code></example>
    private TypeParameterConstraintClauseSyntax NormalizeConstraintClause(TypeParameterConstraintClauseSyntax node)
    {
        (TypeParameterConstraintClauseSyntax normalized, bool changed) =
            node.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                false,
                _newLine,
                _cancellationToken
            );

        normalized = RecordChange(node, normalized, changed, causes: MultilineCauses(node));
        _indentationWalker.UpdateKey(node, normalized);
        return changed ? normalized : node;
    }

    /// <summary>
    /// Normalizes only the host's direct clauses at their established starts before host width processing.
    /// Retains the host baseline and leaves other children to their ordinary traversal.
    /// </summary>
    /// <example>With default options and section baseline 1:
    /// <code><![CDATA[
    /// // Before:
    /// record R<T, U>
    ///     where T : class,
    /// new()
    ///     where U : class;
    /// // After:
    /// record R<T, U>
    ///     where T
    ///         : class,
    ///         new()
    ///     where U : class;
    /// ]]></code></example>
    private TNode NormalizeConstraintClauses<TNode>(TNode node) where TNode : SyntaxNode
    {
        bool changed = false;
        TNode normalized =
            node.ReplaceNodes(
                node.ChildNodes().OfType<TypeParameterConstraintClauseSyntax>(),
                (clause, _) =>
                {
                    TypeParameterConstraintClauseSyntax result = NormalizeConstraintClause(clause);
                    changed |= !ReferenceEquals(clause, result);
                    return result;
                }
            );

        if (!changed)
        {
            return node;
        }

        // Each clause recorded its own normalization; applying the aggregate does not create a host edit.
        _indentationWalker.UpdateKey(node, normalized);
        return normalized;
    }

    /// <summary>
    /// Runs shared section-width processing at the host's selected step, then visits clauses right to left.
    /// Required normalization and earlier host width steps must be complete; the supplied baseline is for expanded clause starts.
    /// Reconciles actual section edits before clause visitors measure their resulting declaration-bounded lines.
    /// </summary>
    /// <example>At max_line_length = 35 with section baseline 1 and default indentation:
    /// <code><![CDATA[
    /// // Before:
    /// record R<T, U> where T : class where U : System.IDisposable, new();
    /// // After:
    /// record R<T, U>
    ///     where T : class
    ///     where U
    ///         : System.IDisposable,
    ///         new();
    /// ]]></code></example>
    private TNode VisitConstraintSection<TNode>(
        TNode node,
        SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
        uint sectionIndentCount,
        Func<TNode, TNode> reconcile
    ) where TNode : SyntaxNode
    {
        (TNode expanded, bool changed) =
            node.ReformatConstraintSectionForWidth(
                clauses,
                sectionIndentCount,
                _formattingOptions,
                _newLine,
                _cancellationToken
            );

        if (changed)
        {
            node = reconcile(ApplyResult(node, (expanded, changed), widthContext: node, widthToken: clauses[0].WhereKeyword));
        }

        return VisitConstraintClauses(node, reconcile);
    }

    /// <summary>
    /// Visits direct clauses right to left after host placement; each clause visitor decides its own expansion.
    /// After an edit, the host callback settles actual section/body placement before visiting the next sibling.
    /// Reconciliation preserves clause count/order and does not initiate another clause-width pass.
    /// </summary>
    /// <example>At max_line_length = 35, with section placement established:
    /// <code><![CDATA[
    /// // Before:
    /// record R<T, U>
    ///     where T : class
    ///     where U : System.IDisposable, new();
    /// // After:
    /// record R<T, U>
    ///     where T : class
    ///     where U
    ///         : System.IDisposable,
    ///         new();
    /// ]]></code></example>
    private TNode VisitConstraintClauses<TNode>(TNode node, Func<TNode, TNode> reconcile) where TNode : SyntaxNode
    {
        for (int index = node.ChildNodes().OfType<TypeParameterConstraintClauseSyntax>().Count() - 1; index >= 0; index--)
        {
            // Fetch each sibling from the latest host snapshot, after any preceding reconciliation.
            TypeParameterConstraintClauseSyntax clause =
                node.ChildNodes().OfType<TypeParameterConstraintClauseSyntax>().ElementAt(index);

            TypeParameterConstraintClauseSyntax visited = (TypeParameterConstraintClauseSyntax)Visit(clause)!;
            if (!ReferenceEquals(clause, visited))
            {
                // The visitor already recorded each edit; applying its result is not another event.
                TypeParameterConstraintClauseSyntax previous = clause;
                TNode result = node.ReplaceNode(previous, visited);
                _indentationWalker.UpdateKey(node, result);
                node = result;
                node = reconcile(node);
            }
        }

        return node;
    }

    /// <summary>
    /// Formats list-owned boundaries in every host while preserving parent-owned placement and traversing children.
    /// Uses the actual constructor's bounded full-line context when available; the host schedules this width step.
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

        normalized = RecordChange(node, normalized, changed, causes: MultilineCauses(node));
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

            normalized = RecordChange(
                node,
                normalized,
                changed,
                widthContext: node.Parent?.Parent is ConstructorDeclarationSyntax constructorContext ? constructorContext : node.SyntaxTree.GetRoot(_cancellationToken),
                widthToken: node.OpenParenToken
            );
        }

        _indentationWalker.UpdateKey(node, normalized);
        ArgumentListSyntax visited = (ArgumentListSyntax)base.VisitArgumentList(normalized)!;
        _indentationWalker.UpdateKey(normalized, visited);

        // A nested list or block can introduce the list's first line break. Normalize this owner's
        // boundaries only after that edit, then let children resolve their resulting structural levels.
        (ArgumentListSyntax result, bool resultChanged) =
            visited.Reformat(_formattingOptions, indent, false, _newLine, _cancellationToken);

        result = RecordChange(visited, result, resultChanged, causes: MultilineCauses(visited));
        _indentationWalker.UpdateKey(visited, result);
        return resultChanged ? base.VisitArgumentList(result) : visited;
    }

    /// <summary>
    /// Establishes interface-owned constraint starts before visiting supported children, then schedules shared
    /// section/clause/type-parameter width processing. Other interface boundaries stay authored; width uses
    /// the current declaration bounds without borrowing enclosing or neighboring declaration text.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// interface I<T>
    /// where T : class { }
    /// // After:
    /// interface I<T>
    ///     where T : class { }
    /// ]]></code></example>
    public override SyntaxNode VisitInterfaceDeclaration(InterfaceDeclarationSyntax node)
    {
        node = ReformatInterfaceStructure(node);
        // Actual member edits can remove shared-line width pressure. Complete them before
        // scheduling section/list fallbacks, then reconcile the resulting header shape.
        InterfaceDeclarationSyntax visited = VisitInterfaceChildren(node);
        InterfaceDeclarationSyntax result = ReformatInterfaceStructure(visited);
        result =
            VisitConstraintSection(
                result,
                result.ConstraintClauses,
                _indentationWalker.GetIndentCount(result.Identifier) + 1,
                ReformatInterfaceStructure
            );

        result = VisitChild(result, result.TypeParameterList, Visit);
        result = ReformatInterfaceStructure(result);
        return ReferenceEquals(result, visited) ? visited : VisitInterfaceChildren(result);
    }

    /// <summary>
    /// Visits supported interface descendants with coordinated clause/list width deferred to their scheduled steps.
    /// Clause interiors remain opaque; list-entry descendants and constrained or unconstrained members stay reachable.
    /// </summary>
    /// <example>With default options, the interface's opening brace stays attached:
    /// <code>
    /// // Before:
    /// interface I {
    ///     void M() { return; }
    /// }
    /// // After:
    /// interface I {
    ///     void M()
    ///     {
    ///         return;
    ///     }
    /// }
    /// </code></example>
    private InterfaceDeclarationSyntax VisitInterfaceChildren(InterfaceDeclarationSyntax node)
    {
        InterfaceDeclarationSyntax visited =
            node.ReplaceNodes(
                node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
                (child, _) => VisitDeclarationChild(child)
            );

        _indentationWalker.UpdateKey(node, visited);
        return visited;
    }

    /// <summary>
    /// Applies eligible clause joins, section placement, then required clause normalization at established baselines.
    /// Retains the interface's enclosing structural context and final clause exterior without width decisions.
    /// </summary>
    /// <example>At name level 0 with default options:
    /// <code><![CDATA[
    /// // Before:
    /// interface I<T, U>
    ///     where T
    ///         :
    ///         class where U : class { }
    /// // After:
    /// interface I<T, U>
    ///     where T
    ///         : class
    ///     where U : class { }
    /// // Before:
    /// interface I<T>
    ///     where T
    ///         : // guard
    ///         class { }
    /// // After (unchanged):
    /// interface I<T>
    ///     where T
    ///         : // guard
    ///         class { }
    /// ]]></code>
    /// A protective comment preserves the colon/constraint separation.</example>
    private InterfaceDeclarationSyntax ReformatInterfaceStructure(InterfaceDeclarationSyntax node)
    {
        node = JoinConstraints(node, node.ConstraintClauses);
        node =
            ApplyResult(
                node,
                node.ReformatConstraintSection(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.Identifier),
                    _newLine,
                    _cancellationToken
                ),
                causes: SectionCauses(node, node.ConstraintClauses)
            );

        return NormalizeConstraintClauses(node);
    }

    /// <summary>
    /// Places record-class and record-struct constraint sections without acquiring other record header/body rules.
    /// Completes supported children before width, then requests section, clause, positional-list, and generic-list steps.
    /// Width is bounded by the record declaration; containing and neighboring declarations own their separation.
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
        result =
            VisitConstraintSection(
                result,
                result.ConstraintClauses,
                _indentationWalker.GetIndentCount(result.Identifier) + 1,
                ReformatRecordStructure
            );

        result = VisitChild(result, result.ParameterList, Visit);
        result = ReformatRecordStructure(result);
        result = VisitChild(result, result.TypeParameterList, Visit);
        result = ReformatRecordStructure(result);

        return ReferenceEquals(result, visited) ? visited : VisitRecordChildren(result);
    }

    /// <summary>
    /// Visits supported record children without repeating independent clause/list width decisions.
    /// Members and list-entry descendants still use ordinary traversal; unsupported interiors retain their layout.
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
        return visited;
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
    private RecordDeclarationSyntax ReformatRecordStructure(RecordDeclarationSyntax node)
    {
        node = JoinConstraints(node, node.ConstraintClauses);
        node =
            ApplyRecordResult(
                node,
                node.ReformatConstraintSection(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.Identifier),
                    _newLine,
                    _cancellationToken
                )
            );

        return NormalizeConstraintClauses(node);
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

        return ApplyResult(node, result, causes: SectionCauses(node, node.ConstraintClauses));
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
            ArgumentListSyntax arguments =>
                VisitDeclarationChild(
                    arguments,
                    current =>
                        current.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(current),
                            false,
                            _newLine,
                            _cancellationToken
                        ),
                    base.VisitArgumentList
                ),
            _ => Visit(node)!
        };
    }

    /// <summary>
    /// Applies the selected child visitor to the current host snapshot, retaining the host's structural baseline.
    /// Hosts select normalization-only traversal or the ordinary visitor at the child's ordered width step.
    /// The supplied part is a direct child, or the constructor initializer's argument list under its cooperation contract.
    /// Visitors record owned edits; composing their results does not transfer ownership to the host or child wrapper.
    /// </summary>
    /// <example>With max_line_length = 30 after constructor body and initializer placement:
    /// <code><![CDATA[
    /// // Before (ordinary argument-list visitor selected):
    /// class C
    /// {
    ///     C(int first, int second)
    ///         : this(first, second, 0)
    ///     { }
    ///     C(int first, int second, int third) { }
    /// }
    /// // After (visited initializer list only):
    /// class C
    /// {
    ///     C(int first, int second)
    ///         : this(
    ///             first,
    ///             second,
    ///             0
    ///         )
    ///     { }
    ///     C(int first, int second, int third) { }
    /// }
    /// ]]></code></example>
    private TNode VisitChild<TNode>(TNode node, SyntaxNode? child, Func<SyntaxNode, SyntaxNode?> visit) where TNode : SyntaxNode
    {
        if (child is null)
        {
            return node;
        }

        SyntaxNode visited = visit(child)!;
        if (ReferenceEquals(child, visited))
        {
            return node;
        }

        // Visitors record each actual owner, which may be inside the child. Replacement alone owns no edit.
        TNode result = node.ReplaceNode(child, visited);
        _indentationWalker.UpdateKey(node, result);
        return result;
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

        normalized = RecordChange(node, normalized, changed, causes: MultilineCauses(node));
        _indentationWalker.UpdateKey(node, normalized);
        TNode visited = (TNode)visitChildren(normalized)!;
        _indentationWalker.UpdateKey(normalized, visited);

        // A descendant can introduce the list's first break while shortening the opener line.
        // Settle required list shape independently of the host's later width fallback.
        (TNode result, bool resultChanged) = normalize(visited);

        result = RecordChange(visited, result, resultChanged, causes: MultilineCauses(visited));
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

        node =
            VisitConstraintSection(
                node,
                node.ConstraintClauses,
                _indentationWalker.GetIndentCount(node.Identifier) + 1,
                ReformatDelegateStructure
            );

        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatDelegateStructure(node);
        node = VisitChild(node, node.TypeParameterList, Visit);
        node = ReformatDelegateStructure(node);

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

            node = ApplyResult(node, (node.WithTypeParameterList(normalized), changed), owner: typeParameters, causes: MultilineCauses(typeParameters));
        }

        (ParameterListSyntax parameters, bool parametersChanged) =
            node.ParameterList.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node.ParameterList),
                false,
                _newLine,
                _cancellationToken
            );

        return ApplyResult(node, (node.WithParameterList(parameters), parametersChanged), owner: node.ParameterList, causes: MultilineCauses(node.ParameterList));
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
    private DelegateDeclarationSyntax ReformatDelegateStructure(DelegateDeclarationSyntax node)
    {
        node = JoinConstraints(node, node.ConstraintClauses);
        node =
            ApplyResult(
                node,
                node.ReformatConstraintPlacement(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.Identifier),
                    _newLine,
                    _cancellationToken
                ),
                causes: SectionCauses(node, node.ConstraintClauses)
            );

        return NormalizeConstraintClauses(node);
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

        normalized = RecordChange(node, normalized, changed, causes: MultilineCauses(node, FirstHeaderToken(node)));
        _indentationWalker.UpdateKey(node, normalized);
        LocalFunctionStatementSyntax visited = (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(normalized)!;
        _indentationWalker.UpdateKey(normalized, visited);

        (LocalFunctionStatementSyntax result, bool attributesChanged) =
            visited.ReformatAttributePlacement(_formattingOptions, indentCount, _newLine, _cancellationToken);

        result = RecordChange(visited, result, attributesChanged, causes: MultilineCauses(visited, FirstHeaderToken(visited)));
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

        _indentationWalker.UpdateKey(node, visited);
        return visited;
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
    private StructDeclarationSyntax ReformatStructStructure(StructDeclarationSyntax node)
    {
        node = JoinConstraints(node, node.ConstraintClauses);
        node = ReformatStructPlacement(node);
        node = NormalizeConstraintClauses(node);
        node = ReformatStructPlacement(node);
        return NormalizeConstraintClauses(node);
    }

    private StructDeclarationSyntax ReformatStructPlacement(StructDeclarationSyntax node) =>
        ApplyStructResult(
            node,
            node.ReformatConstraintPlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node.Identifier),
                _newLine,
                _cancellationToken
            )
        );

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
        node =
            VisitConstraintSection(
                node,
                node.ConstraintClauses,
                _indentationWalker.GetIndentCount(node.Identifier) + 1,
                ReformatStructStructure
            );

        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatStructStructure(node);
        node = VisitChild(node, node.TypeParameterList, Visit);
        node = ReformatStructStructure(node);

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

        return ApplyResult(node, result, causes: SectionCauses(node, node.ConstraintClauses));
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
            ),
            causes: MultilineCauses(node, node.GetFirstHeaderToken())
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
            MethodDeclarationSyntax newNode = RecordChange(node, node.WithLeadingTrivia(leadingTrivia), true);

            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
        }

        node = ReformatMethodStructure(node);
        node = VisitChild(node, node.TypeParameterList, VisitDeclarationChild);
        node = VisitChild(node, node.ParameterList, VisitDeclarationChild);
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

        return ApplyResult(node, (node.WithReturnType(normalized), changed), owner: refType);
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
    private MethodDeclarationSyntax ReformatMethodStructure(MethodDeclarationSyntax node)
    {
        node = JoinConstraints(node, node.ConstraintClauses);
        node =
            ApplyResult(
                node,
                node.ReformatHeader(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                ),
                causes: SectionCauses(node, node.ConstraintClauses)
            );

        // Section classification already observes breaks inside clauses and their comments.
        // Normalize clause boundaries at the established baseline; clause formatting reapplies eligible joins.
        node = NormalizeConstraintClauses(node);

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
                node = ReformatBodyBoundary(node, newLineRequired: true, expandForWidth: true);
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
                    newNode = RecordChange(
                        node,
                        newNode,
                        true,
                        causes: ArrowPlacementCauses(node, expressionBody, lastHeaderSyntaxNode, expandedConstraintSection, ExpandedSectionCauses(node))
                    );
                    _indentationWalker.UpdateKey(node, newNode);
                    node = newNode;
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
                normalizedSemicolon = RecordChange(node, normalizedSemicolon, true);
                _indentationWalker.UpdateKey(node, normalizedSemicolon);
                node = normalizedSemicolon;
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
                node = ReformatExpression(node, leadingArrowToken: false, newLineRequired: true, expandForWidth: true);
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
        node =
            VisitConstraintSection(
                node,
                node.ConstraintClauses,
                _indentationWalker.GetIndentCount(node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier) + 1,
                ReformatMethodStructure
            );

        // The list owns chopping. Settle its newly multiline header/body before testing
        // any boundary to its left, so name movement cannot bypass a sufficient chop.
        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatMethodStructure(node);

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
                    ),
                    widthContext: node,
                    widthToken: name
                );
            node = ReformatMethodStructure(node);
            node = VisitChild(node, node.TypeParameterList, VisitDeclarationChild);
            node = VisitChild(node, node.ParameterList, VisitDeclarationChild);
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
                    ),
                    widthContext: node,
                    widthToken: node.ReturnType.GetFirstToken()
                );
            node = ReformatMethodStructure(node);
            node = VisitChild(node, node.TypeParameterList, VisitDeclarationChild);
            node = VisitChild(node, node.ParameterList, VisitDeclarationChild);
        }

        // Generic splitting is last; reconcile the actual child result before settling other lists' baselines.
        node = VisitChild(node, node.TypeParameterList, Visit);
        node = ReformatMethodStructure(node);
        node = VisitChild(node, node.ParameterList, VisitDeclarationChild);

        // Name/list movement can increase section indentation after the earlier clause-width pass.
        node = NormalizeConstraintClauses(node);
        return VisitConstraintClauses(node, ReformatMethodStructure);
    }

    /// <summary>
    /// Applies each clause's eligible colon join in its current parent snapshot before section classification.
    /// Only clause-owned boundary edges change; host placement and cached declaration context are preserved.
    /// Records each clause's own change before replacing the parent, without attributing its interior edit to the host.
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
    private TNode JoinConstraints<TNode>(
        TNode node,
        SyntaxList<TypeParameterConstraintClauseSyntax> clauses
    )
        where TNode : SyntaxNode
    {
        bool changed = false;
        TNode normalized =
            node.ReplaceNodes(
                clauses,
                (clause, _) =>
                {
                    (TypeParameterConstraintClauseSyntax joined, bool clauseChanged) = clause.JoinFirstConstraint(_cancellationToken);
                    joined = RecordChange(clause, joined, clauseChanged);
                    changed |= clauseChanged;
                    return joined;
                }
            );

        if (!changed)
        {
            return node;
        }

        _indentationWalker.UpdateKey(node, normalized);
        return normalized;
    }

    private bool CanWrap(MethodDeclarationSyntax node, SyntaxToken token) =>
        token.GetPreviousToken().Span.ConnectsOnTheSameLineWith(token.Span, node.SyntaxTree, _cancellationToken)
        && node.IsMaxLineLengthExceeded(_formattingOptions, token, _cancellationToken);

    /// <summary>
    /// Transfers replacement context and records the operation's owner, which defaults to the replaced node.
    /// Child-interior operations pass their child explicitly even when applying the result replaces its parent.
    /// </summary>
    /// <example>
    /// Replacing M after normalizing M.ParameterList records the list's change, not a method-header change.
    /// Replacing M after moving its body records M's own change.
    /// </example>
    private TNode ApplyResult<TNode>(
        TNode node,
        (TNode Node, bool Changed) result,
        SyntaxNode? owner = null,
        ImmutableArray<int> causes = default,
        SyntaxNode? widthContext = null,
        SyntaxToken widthToken = default
    )
        where TNode : SyntaxNode
    {
        if (!result.Changed)
        {
            return node;
        }

        TNode tracked = RecordChange(node, result.Node, true, owner, causes, widthContext, widthToken);
        _indentationWalker.UpdateKey(node, tracked);
        return tracked;
    }

    private MethodDeclarationSyntax ReformatBodyBoundary(MethodDeclarationSyntax node, bool newLineRequired, bool expandForWidth = false)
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
            newNode = RecordChange(
                node,
                newNode,
                true,
                causes: newLineRequired && !node.Body!.HasChildrenOrComments(_cancellationToken) && !expandForWidth ? MultilineCauses(node, node.GetFirstHeaderToken()) : [],
                widthContext: expandForWidth ? node : null,
                widthToken: node.Body!.OpenBraceToken
            );
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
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
            newNode = RecordChange(node, node.WithBody(newBody), true);
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
        }

        return node;
    }

    private MethodDeclarationSyntax ReformatExpression(
        MethodDeclarationSyntax node,
        bool leadingArrowToken,
        bool newLineRequired,
        bool expandForWidth = false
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
            MethodDeclarationSyntax newNode =
                RecordChange(
                    node,
                    node.WithExpressionBody(newBody),
                    true,
                    owner: node.ExpressionBody,
                    causes: leadingArrowToken
                        ? _changes?.PlacementCauses(node.ExpressionBody!.ArrowToken) ?? []
                        : newLineRequired && !expandForWidth ? MultilineCauses(node, node.GetFirstHeaderToken()) : [],
                    widthContext: expandForWidth ? node : null,
                    widthToken: node.ExpressionBody!.Expression.GetFirstToken()
                );

            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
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
            newNode = RecordChange(node, newNode, true);
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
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
            newNode = RecordChange(node, node.WithExpressionBody(newBody), true);
            _indentationWalker.UpdateKey(node, newNode);
            node = newNode;
        }

        return node;
    }
}

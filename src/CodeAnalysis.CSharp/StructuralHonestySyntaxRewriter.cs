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
        if (node is null || node.ContainsDiagnostics || node.IsPartOfStructuredTrivia())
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

    /// <summary>Applies child joins before supplied-type width so the updated using prefix remains in the measurement.</summary>
    /// <example>At max_line_length = 20:
    /// <code><![CDATA[
    /// // Before:
    /// using Pair = System.Tuple
    /// <int>;
    /// // After:
    /// using Pair = System.Tuple<
    ///     int
    /// >;
    /// ]]></code></example>
    public override SyntaxNode? VisitUsingDirective(UsingDirectiveSyntax node) => VisitSuppliedTypeHost(node);

    /// <summary>
    /// Applies name-owned attachment before delegating list interiors, retaining the name's structural baseline.
    /// Protected opener separation uses the list's newly resolved internal continuation.
    /// </summary>
    /// <example><code><![CDATA[
    /// // Before:
    /// Tuple
    ///     <int> value;
    /// // After:
    /// Tuple<int> value;
    /// ]]></code></example>
    public override SyntaxNode? VisitGenericName(GenericNameSyntax node)
    {
        node =
            ApplyResult(
                node,
                node.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                )
            );

        return VisitChild(node, node.TypeArgumentList, Visit);
    }

    /// <summary>
    /// Normalizes supplied-list boundaries and required child shapes before outer-to-inner width decisions.
    /// Entry starts move independently; descendants resolve their baselines in the actual resulting list.
    /// </summary>
    /// <example>With max_line_length = 30:
    /// <code><![CDATA[
    /// // Before:
    /// Dictionary<int, Tuple<string, long>> value;
    /// // After:
    /// Dictionary<
    ///     int,
    ///     Tuple<string, long>
    /// > value;
    /// ]]></code></example>
    public override SyntaxNode? VisitTypeArgumentList(TypeArgumentListSyntax node) =>
        ReformatTypeArgumentList(node, includeWidth: true);

    /// <summary>Applies required list layout and, when requested by its owner, outer-before-inner width processing.</summary>
    /// <example><c>Tuple&lt;int&gt;</c> stays compact with includeWidth = false; an authored multiline list always normalizes.</example>
    private TypeArgumentListSyntax ReformatTypeArgumentList(TypeArgumentListSyntax node, bool includeWidth)
    {
        // Actual child joins can remove the outer physical-span trigger before its shape is selected.
        node = VisitTypeEntries(node, NormalizeSuppliedTypes);
        node = Normalize(node);
        node = VisitTypeEntries(node, NormalizeSuppliedTypes);

        if (includeWidth)
        {
            if (
                node.LessThanToken.Span.ConnectsOnTheSameLineWith(
                    node.GreaterThanToken.Span,
                    node.SyntaxTree,
                    _cancellationToken
                )
                && node.LessThanToken.IsMaxLineLengthExceeded(_formattingOptions, _cancellationToken)
            )
            {
                node =
                    ApplyResult(
                        node,
                        node.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(node),
                            true,
                            _newLine,
                            _cancellationToken
                        )
                    );
            }

            node = VisitTypeEntries(node, FormatSuppliedTypes);
            node = Normalize(node);
            node = VisitTypeEntries(node, NormalizeSuppliedTypes);
        }

        return node;

        TypeArgumentListSyntax Normalize(TypeArgumentListSyntax current) =>
            ApplyResult(
                current,
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    false,
                    _newLine,
                    _cancellationToken
                )
            );
    }

    /// <summary>Visits direct supplied types sequentially in the list's current snapshot.</summary>
    /// <example>After outer chopping, <c>Tuple&lt;int&gt;</c> is measured on its entry line, not the former opener line.</example>
    private TypeArgumentListSyntax VisitTypeEntries(
        TypeArgumentListSyntax node,
        Func<SyntaxNode, SyntaxNode?> visit
    )
    {
        for (int index = 0; index < node.Arguments.Count; index++)
        {
            node = VisitChild(node, node.Arguments[index], visit);
        }

        return node;
    }

    /// <summary>Requests actual required descendant edits while reserving supplied-type width for the enclosing owner.</summary>
    /// <example><c>Tuple&lt;int&gt;</c> stays compact regardless of width; an authored multiline list still normalizes.</example>
    private SyntaxNode NormalizeSuppliedTypes(SyntaxNode node)
    {
        if (node.IsPartOfStructuredTrivia() || node.ContainsDiagnostics)
        {
            return node;
        }

        switch (node)
        {
            case GenericNameSyntax name:
                node =
                    ApplyResult(
                        name,
                        name.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(name),
                            _newLine,
                            _cancellationToken
                        )
                    );

                break;

            case TypeArgumentListSyntax list:
                return ReformatTypeArgumentList(list, includeWidth: false);

            case RefTypeSyntax refType:
                node =
                    ApplyResult(
                        refType,
                        refType.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(refType.Type),
                            _newLine,
                            _cancellationToken
                        )
                    );

                break;

            case ArgumentListSyntax arguments:
                arguments = (ArgumentListSyntax)JoinSuppliedTypes(arguments);

                arguments =
                    ApplyResult(
                        arguments,
                        arguments.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(arguments),
                            false,
                            _newLine,
                            _cancellationToken
                        )
                    );

                arguments = VisitDirectChildren(arguments, NormalizeSuppliedTypes);

                return ApplyResult(
                    arguments,
                    arguments.Reformat(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(arguments),
                        false,
                        _newLine,
                        _cancellationToken
                    )
                );
        }

        return VisitDirectChildren(node, NormalizeSuppliedTypes);
    }

    /// <summary>
    /// Completes only supplied-type width in the current owner snapshot, after its earlier operations have returned.
    /// Does not restart enclosing argument, attribute, or declaration width sequences.
    /// </summary>
    /// <example>After a property call chops its arguments, its remaining overlong opener line can chop <c>Tuple&lt;int, string&gt;</c>.</example>
    private SyntaxNode FormatSuppliedTypes(SyntaxNode node)
    {
        if (node.IsPartOfStructuredTrivia() || node.ContainsDiagnostics)
        {
            return node;
        }

        return node is TypeArgumentListSyntax list
            ? ReformatTypeArgumentList(list, includeWidth: true)
            : VisitDirectChildren(node, FormatSuppliedTypes);
    }

    /// <summary>Applies each direct child's selected operation in the owner's updated snapshot.</summary>
    /// <example>After a child shortens a line, the next child measures the new prefix rather than the original text.</example>
    private TNode VisitDirectChildren<TNode>(TNode node, Func<SyntaxNode, SyntaxNode?> visit)
        where TNode : SyntaxNode
    {
        ChildSyntaxList children = node.ChildNodesAndTokens();

        for (int index = 0; index < children.Count; index++)
        {
            if (children[index].AsNode() is not { } child)
            {
                continue;
            }

            // Operations replace direct children without adding/removing slots; refresh after each actual edit.
            node = VisitChild(node, child, visit);
            children = node.ChildNodesAndTokens();
        }

        return node;
    }

    /// <summary>
    /// Applies only whitespace joins and unprotected omitted collapse before a containing owner selects its physical shape.
    /// Guarded-boundary and ordinary-list indentation wait for parent placement, avoiding lossy intermediate comment shifts.
    /// </summary>
    /// <example><code><![CDATA[
    /// // Before:
    /// F(Enumerable.Empty
    ///     <int>());
    /// // After:
    /// F(Enumerable.Empty<int>());
    /// ]]></code>
    /// The child join removes the value list's multiline trigger before that owner chooses chopping.</example>
    private SyntaxNode JoinSuppliedTypes(SyntaxNode node)
    {
        if (node.IsPartOfStructuredTrivia())
        {
            return node;
        }

        if (node is GenericNameSyntax name)
        {
            node = ApplyResult(name, name.JoinTypeArgumentList(_cancellationToken));
        }

        bool childrenChanged = false;

        SyntaxNode joined =
            node.ReplaceNodes(
                node.ChildNodes(),
                (child, _) =>
                {
                    SyntaxNode result = JoinSuppliedTypes(child);
                    childrenChanged |= !ReferenceEquals(child, result);

                    return result;
                }
            );

        node = ApplyResult(node, (joined, childrenChanged));

        return
            node is TypeArgumentListSyntax list && list.HasUnprotectedOmittedInterior()
                ? ApplyResult(
                    list,
                    list.Reformat(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(list),
                        false,
                        _newLine,
                        _cancellationToken
                    )
                )
                : node;
    }

    /// <summary>Schedules value-argument width before supplied types through the direct callee owner.</summary>
    /// <example>At max_line_length = 40 and statement baseline 2:
    /// <code><![CDATA[
    /// // Before:
    ///         Enumerable.Repeat<string>("value", 10);
    /// // After:
    ///         Enumerable.Repeat<string>(
    ///             "value",
    ///             10
    ///         );
    /// ]]></code></example>
    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        node = VisitChild(node, node.Expression, NormalizeSuppliedTypes);
        node = VisitChild(node, node.ArgumentList, VisitDeclarationChild);
        node = VisitChild(node, node.ArgumentList, Visit);
        node = VisitChild(node, node.Expression, Visit);

        return node;
    }

    /// <summary>Schedules a present creation argument list before type width; absent lists and exterior boundaries stay intact.</summary>
    /// <example>At max_line_length = 50 and field baseline 1:
    /// <code><![CDATA[
    /// // Before:
    ///     object value = new System.Tuple<int, int>(1234, 5678);
    /// // After:
    ///     object value = new System.Tuple<int, int>(
    ///         1234,
    ///         5678
    ///     );
    /// ]]></code></example>
    public override SyntaxNode? VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
    {
        node = VisitChild(node, node.Type, NormalizeSuppliedTypes);
        node = VisitChild(node, node.ArgumentList, VisitDeclarationChild);
        node = VisitChild(node, node.ArgumentList, Visit);
        node = VisitChild(node, node.Type, Visit);

        return VisitChild(node, node.Initializer, Visit);
    }

    /// <summary>
    /// Runs ordinary host processing after the caller's initial attribute placement, then schedules
    /// right-to-left attribute-interior width processing against actual host edits.
    /// List-entry width waits until the containing list has reconciled required entry placement.
    /// The final ordinary-host callback reconciles resulting placement without reentering this orchestration.
    /// </summary>
    /// <example>With max_line_length = 50 and default indentation:
    /// <code>
    /// // Before:
    ///     [System.Obsolete] public void ExecuteWithDetailedName() { }
    /// // After:
    ///     [System.Obsolete]
    ///     public void ExecuteWithDetailedName() { }
    /// </code>
    /// The sufficient exterior split leaves the compact body and attribute interior intact.</example>
    private SyntaxNode? VisitAttributeHost<TNode>(TNode node, Func<TNode, SyntaxNode?> visitHost)
        where TNode : SyntaxNode
    {
        if (node.GetAttributeLists().Count == 0)
        {
            return visitHost(node);
        }

        TNode visited = (TNode)visitHost(node)!;
        _indentationWalker.UpdateKey(node, visited);
        TNode result = ReformatAttributeHost(visited);

        // Each child visitor owns its width decision in the latest host snapshot.
        for (int index = result.GetAttributeLists().Count - 1; index >= 0; index--)
        {
            AttributeListSyntax list = result.GetAttributeLists()[index];
            AttributeListSyntax formatted = (AttributeListSyntax)VisitAttributeList(list)!;

            if (!ReferenceEquals(list, formatted))
            {
                result = ApplyResult(result, (result.ReplaceNode(list, formatted), true));
                result = ReformatAttributeHost(result);
            }
        }

        return ReferenceEquals(result, visited) ? visited : visitHost(result);
    }

    /// <summary>
    /// Establishes root entry starts before attribute width decisions and supported child visits.
    /// Attribute-sequence boundaries and child interiors remain with their existing owners.
    /// </summary>
    /// <example>With max_line_length = 49, separation avoids unnecessary attribute expansion:
    /// <code>
    /// // Before:
    /// using System; [assembly: System.CLSCompliant(true)] class A { }
    /// // After:
    /// using System;
    /// [assembly: System.CLSCompliant(true)] class A { }
    /// </code></example>
    public override SyntaxNode? VisitCompilationUnit(CompilationUnitSyntax node)
    {
        node = ApplyResult(node, node.ReformatEntryStarts(_formattingOptions, _newLine, _cancellationToken));

        return VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);
    }

    public override SyntaxNode? VisitEnumDeclaration(EnumDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitEnumMemberDeclaration(EnumMemberDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitAccessorDeclaration(AccessorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitSuppliedTypeHost);

    /// <summary>Composes supported children before measuring supplied types against the current host's full text.</summary>
    /// <example>Joining a property's <c>Tuple</c> and <c>&lt;int&gt;</c> retains its identifier and accessor suffix in the width check.</example>
    private SyntaxNode VisitSuppliedTypeHost<TNode>(TNode node) where TNode : SyntaxNode
    {
        node = (TNode)JoinSuppliedTypes(node);

        node =
            VisitDirectChildren(
                node,
                child =>
                    child switch
                    {
                        TypeSyntax or ExplicitInterfaceSpecifierSyntax => NormalizeSuppliedTypes(child),
                        AttributeListSyntax => VisitDeclarationChild(child),
                        _ => Visit(child)
                    }
            );

        return FormatSuppliedTypes(node);
    }

    /// <summary>Preserves the local declaration's prefix and terminator while completing supplied-type formatting.</summary>
    /// <example>After joining a local's detached generic opener, its variable name still contributes to list width.</example>
    public override SyntaxNode? VisitLocalDeclarationStatement(LocalDeclarationStatementSyntax node) =>
        VisitSuppliedTypeHost(node);

    /// <summary>Completes initializer operations before supplied-type width in the actual variable declaration.</summary>
    /// <example>A sufficient target-typed <c>new(1, 2)</c> argument split leaves the declared <c>Tuple&lt;int, int&gt;</c> compact.</example>
    public override SyntaxNode? VisitVariableDeclaration(VariableDeclarationSyntax node) => VisitSuppliedTypeHost(node);

    public override SyntaxNode? VisitEventDeclaration(EventDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitSuppliedTypeHost);

    public override SyntaxNode? VisitFieldDeclaration(FieldDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitField);

    /// <summary>
    /// Revisits the direct variable declaration after actual child edits so supported descendants
    /// measure the current field prefix. Field and initializer boundaries remain with their owners.
    /// </summary>
    /// <example>With max_line_length = 40 at declaration level 1:
    /// <code><![CDATA[
    /// // Before:
    ///     System.Func<int> f = [System.Obsolete]
    /// () => 0;
    /// // After:
    ///     System.Func<int> f = [
    ///         System.Obsolete
    ///     ]
    ///     () => 0;
    /// ]]></code>
    /// Exterior correction must not hide the still-overlong field prefix from the attribute visitor.</example>
    private SyntaxNode? VisitField(FieldDeclarationSyntax node)
    {
        FieldDeclarationSyntax visited = (FieldDeclarationSyntax)VisitSuppliedTypeHost(node);

        return ReferenceEquals(node, visited) ? visited : VisitChild(visited, visited.Declaration, Visit);
    }

    public override SyntaxNode? VisitEventFieldDeclaration(EventFieldDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitSuppliedTypeHost);

    public override SyntaxNode? VisitDestructorDeclaration(DestructorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitSuppliedTypeHost);

    public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitSuppliedTypeHost);

    public override SyntaxNode? VisitParameter(ParameterSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitTypeParameter(TypeParameterSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitSuppliedTypeHost);

    /// <summary>Completes the foreach body before supplied-type width in its current type and expression children.</summary>
    /// <example>Expanding an authored inline loop body can leave <c>Tuple&lt;int&gt;</c> in the header compact.</example>
    public override SyntaxNode? VisitForEachStatement(ForEachStatementSyntax node) => VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitForStatement(ForStatementSyntax node) => VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitForEachVariableStatement(ForEachVariableStatementSyntax node) =>
        VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitIfStatement(IfStatementSyntax node) => VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitWhileStatement(WhileStatementSyntax node) => VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitUsingStatement(UsingStatementSyntax node) => VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitLockStatement(LockStatementSyntax node) => VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitFixedStatement(FixedStatementSyntax node) => VisitStatementHeaderHost(node);

    public override SyntaxNode? VisitCatchClause(CatchClauseSyntax node) => VisitStatementHeaderHost(node);

    /// <summary>
    /// Applies direct body edits before visiting header children in their updated full-line context.
    /// The host schedules existing child operations without introducing header or body placement rules.
    /// </summary>
    /// <example>At width 65, <c>for (Tuple&lt;int&gt; x = null; x != null;) { Use(x); }</c>
    /// retains its compact type after the block places <c>Use(x);</c> and its closer on separate lines.</example>
    private TNode VisitStatementHeaderHost<TNode>(TNode node) where TNode : SyntaxNode
    {
        node = (TNode)JoinSuppliedTypes(node);

        node =
            VisitDirectChildren(
                node,
                child =>
                    child is StatementSyntax or ElseClauseSyntax
                        ? Visit(child)
                        : child
            );

        return VisitDirectChildren(
            node,
            child =>
                child is StatementSyntax or ElseClauseSyntax
                    ? child
                    : Visit(child)
        );
    }

    /// <summary>
    /// Normalizes only direct attribute lists while other children retain ordinary visitors.
    /// Keeps the attached host when no child changes, preserving full-line context for later width decisions.
    /// </summary>
    /// <example>At declaration level 1 after exterior placement, with default options:
    /// <code>
    /// // Before:
    ///     [System.Obsolete
    ///     ]
    ///     int field;
    /// // After:
    ///     [
    ///         System.Obsolete
    ///     ]
    ///     int field;
    /// </code>
    /// Only the direct list's interior changes; exterior placement remains host-owned.</example>
    private TNode VisitAttributeHostChildren<TNode>(TNode node) where TNode : SyntaxNode
    {
        bool changed = false;

        TNode visited =
            node.ReplaceNodes(
                node.ChildNodes(),
                (child, _) =>
                {
                    SyntaxNode result =
                        child is AttributeListSyntax
                            ? VisitDeclarationChild(child)
                            : Visit(child)!;

                    changed |= !ReferenceEquals(child, result);

                    return result;
                }
            );

        // ReplaceNodes can detach even unchanged syntax; retain the original context on a no-op.
        if (!changed)
        {
            return node;
        }

        _indentationWalker.UpdateKey(node, visited);

        return visited;
    }

    /// <summary>
    /// Places host-owned attribute boundaries before other host width steps, then normalizes direct list interiors.
    /// Required list changes are actual edits; following host code and sibling lists use the resulting host baseline.
    /// </summary>
    /// <example>At declaration level 1:
    /// <code>
    /// // Before:
    ///     [System.Obsolete
    ///     ] void M() { }
    /// // After:
    ///     [
    ///         System.Obsolete
    ///     ]
    ///     void M() { }
    /// </code></example>
    private TNode ReformatAttributeHost<TNode>(TNode node) where TNode : SyntaxNode
    {
        if (node.GetAttributeLists().Count == 0)
        {
            return node;
        }

        node =
            ApplyResult(
                node,
                node.ReformatAttributeSequence(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                )
            );

        node = NormalizeAttributeHost(node);

        return ApplyResult(
            node,
            node.ReformatAttributeSequence(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken
            )
        );
    }

    /// <summary>
    /// Settles required exterior and list-owned boundaries before the host's scheduled width operations.
    /// Reconciles physical breaks introduced by normalization without deciding any width expansion.
    /// </summary>
    /// <example>At level 1, <c>[A] void M() { }</c> remains inline regardless of width;
    /// an authored break between [A] and [B] places both [B] and the following header on separate lines.</example>
    private TNode NormalizeAttributeHost<TNode>(TNode node) where TNode : SyntaxNode
    {
        if (node.GetAttributeLists().Count == 0)
        {
            return node;
        }

        node =
            ApplyResult(
                node,
                node.NormalizeAttributeSequence(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node),
                    _newLine,
                    _cancellationToken
                )
            );

        for (int index = 0; index < node.GetAttributeLists().Count; index++)
        {
            AttributeListSyntax list = node.GetAttributeLists()[index];

            (AttributeListSyntax normalized, bool changed) =
                list.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(list),
                    false,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyResult(node, (node.ReplaceNode(list, normalized), changed));
        }

        return ApplyResult(
            node,
            node.NormalizeAttributeSequence(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken
            )
        );
    }

    /// <summary>
    /// Owns internal attribute-list width expansion at the host's scheduled step, after required normalization
    /// and earlier host width reductions. Measures the current host context; attribute arguments stay opaque.
    /// </summary>
    /// <example>At baseline 1 with default options and host placement already established:
    /// <code>
    /// // Before:
    ///     [System.Obsolete,
    /// System.CLSCompliant(false)]
    ///     void M() { }
    /// // After:
    ///     [
    ///         System.Obsolete,
    ///         System.CLSCompliant(false)
    ///     ]
    ///     void M() { }
    /// </code>
    /// Supported descendants are visited separately; attribute-argument interiors have no list formatter.</example>
    /// <example>At baseline 0 and max_line_length = 32, after exterior placement:
    /// <code>
    /// // Before:
    /// [System.Obsolete, System.Serializable]
    /// struct S { }
    /// // After:
    /// [
    ///     System.Obsolete,
    ///     System.Serializable
    /// ]
    /// struct S { }
    /// </code></example>
    public override SyntaxNode? VisitAttributeList(AttributeListSyntax node)
    {
        AttributeListSyntax normalized = (AttributeListSyntax)VisitDeclarationChild(node);

        if (
            normalized.OpenBracketToken.Span.ConnectsOnTheSameLineWith(
                normalized.CloseBracketToken.Span,
                normalized.SyntaxTree,
                _cancellationToken
            )
            && (node.Parent ?? node).IsAttributeLineLengthExceeded(node, _formattingOptions, _cancellationToken)
        )
        {
            normalized =
                ApplyResult(
                    normalized,
                    normalized.Reformat(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(normalized),
                        true,
                        _newLine,
                        _cancellationToken
                    )
                );
        }

        return normalized;
    }

    // Regardless of DoAnalysisOnly && ChangesApplied we don't go into trivia 
    public override SyntaxToken VisitToken(SyntaxToken token) => token;

    public override SyntaxNode? VisitIndexerDeclaration(IndexerDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitIndexer);

    /// <summary>
    /// Revisits indexer parameters in the actual updated indexer after child edits, retaining their current full-line prefix.
    /// Only supported parameter descendants format; bracketed-list and indexer header/body boundaries stay authored.
    /// </summary>
    /// <example>With max_line_length = 20 at declaration level 1:
    /// <code>
    /// // Before:
    ///     int this[[In, Out]
    /// int i] =&gt; i;
    /// // After:
    ///     int this[[
    ///         In,
    ///         Out
    ///     ]
    ///     int i] =&gt; i;
    /// </code>
    /// Correcting the parameter's exterior indentation cannot hide the still-overlong indexer prefix.</example>
    private SyntaxNode? VisitIndexer(IndexerDeclarationSyntax node)
    {
        IndexerDeclarationSyntax visited = (IndexerDeclarationSyntax)VisitSuppliedTypeHost(node);

        return ReferenceEquals(node, visited) ? visited : VisitChild(visited, visited.ParameterList, Visit);
    }

    /// <summary>Settles base-child joins before class attribute and constraint placement classify the header.</summary>
    /// <example>
    /// <code><![CDATA[
    /// // Before:
    /// class C<T>() : B
    ///     (1) where T : class { }
    /// // After:
    /// class C<T>() : B(1) where T : class { }
    /// ]]></code></example>
    public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node)
    {
        node = VisitChild(node, node.BaseList, VisitDeclarationChild);

        return VisitAttributeHost(ReformatAttributeHost(node), VisitClass);
    }

    /// <summary>
    /// Establishes class-owned constraint starts before visiting supported descendants.
    /// Reconciles actual child changes before section, clause, base-list, parameter, and type-parameter width steps.
    /// Other class header and body boundaries retain their authored layout.
    /// Width uses the current declaration bounds, excluding enclosing and neighboring declarations.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// class C<T>
    /// where T : class { }
    /// // After:
    /// class C<T>
    ///     where T : class { }
    /// ]]></code></example>
    private SyntaxNode? VisitClass(ClassDeclarationSyntax node)
    {
        node = ReformatClassStructure(node);
        node = ReformatClassLists(node);
        node = ReformatClassStructure(node);

        // Width sees completed descendant edits. A method sharing this line may have removed
        // the pressure already; analysis and fixing must make the same section decision.
        ClassDeclarationSyntax visited = VisitClassChildren(node);
        ClassDeclarationSyntax result = ReformatClassStructure(visited);

        result =
            VisitConstraintSection(
                result,
                result.ConstraintClauses,
                _indentationWalker.GetIndentCount(result.Identifier) + 1,
                ReformatClassStructure
            );

        result = VisitChild(result, result.BaseList, ReformatBaseListWidth);
        result = ReformatClassStructure(result);
        result = VisitChild(result, result.ParameterList, Visit);
        result = ReformatClassStructure(result);
        result = VisitChild(result, result.TypeParameterList, Visit);
        result = ReformatClassStructure(result);
        result = VisitChild(result, result.BaseList, Visit);

        return ReferenceEquals(result, visited) ? visited : VisitClassChildren(result);
    }

    /// <summary>
    /// Visits supported class descendants with direct-list and clause width deferred to their scheduled steps.
    /// Normalizes required list shape and reconciles actual entry edits without moving other class boundaries.
    /// </summary>
    /// <example>At opener level 0 with default options:
    /// <code><![CDATA[
    /// // Before:
    /// class C<T>(int first,
    /// int second) { }
    /// // After (list boundaries only):
    /// class C<T>(
    ///     int first,
    ///     int second
    /// ) { }
    /// ]]></code></example>
    private ClassDeclarationSyntax VisitClassChildren(ClassDeclarationSyntax node)
    {
        ClassDeclarationSyntax visited =
            node.ReplaceNodes(
                node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
                (child, _) => VisitDeclarationChild(child)
            );

        _indentationWalker.UpdateKey(node, visited);

        return visited;
    }

    /// <summary>
    /// Normalizes required direct-list layout before list descendants make independent width decisions.
    /// Preserves entry interiors and opener placement; the caller reconciles resulting section starts.
    /// </summary>
    /// <example>At opener level 0 with default options:
    /// <code><![CDATA[
    /// // Before:
    /// class C<T>(int first,
    /// int second) { }
    /// // After:
    /// class C<T>(
    ///     int first,
    ///     int second
    /// ) { }
    /// ]]></code></example>
    private ClassDeclarationSyntax ReformatClassLists(ClassDeclarationSyntax node)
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

        if (node.ParameterList is { } parameters)
        {
            (ParameterListSyntax normalized, bool changed) =
                parameters.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(parameters),
                    false,
                    _newLine,
                    _cancellationToken
                );

            node = ApplyResult(node, (node.WithParameterList(normalized), changed));
        }

        return node;
    }

    /// <summary>
    /// Applies eligible clause joins, places all class section starts, then normalizes clause interiors.
    /// Placement precedes baseline queries so siblings never inherit a previous constraint's continuation level.
    /// </summary>
    /// <example>With default options:
    /// <code><![CDATA[
    /// // Before:
    /// class C<T, U>
    ///     where T
    ///         : class,
    ///         new() where U : class { }
    /// // After:
    /// class C<T, U>
    ///     where T
    ///         : class,
    ///         new()
    ///     where U : class { }
    /// ]]></code></example>
    private ClassDeclarationSyntax ReformatClassStructure(ClassDeclarationSyntax node)
    {
        bool joinsChanged = false;

        ClassDeclarationSyntax joined =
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
                node.ReformatConstraintSection(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.Identifier) + 1,
                    _newLine,
                    _cancellationToken
                )
            );

        return NormalizeConstraintClauses(node);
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

    public override SyntaxNode VisitExtensionBlockDeclaration(ExtensionBlockDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitExtension)!;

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
    private SyntaxNode VisitExtension(ExtensionBlockDeclarationSyntax node)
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

        if (
            normalized.IsCompactCommentOnly(_cancellationToken)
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

    // Correct declaration-leading indentation before exterior width; authored excess must not force an early split.
    public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node) =>
        VisitAttributeHost(NormalizeAttributeHost(node), VisitConstructor);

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
    private SyntaxNode? VisitConstructor(ConstructorDeclarationSyntax node)
    {
        (SyntaxTriviaList leading, bool leadingChanged) =
            node.ReformatLeadingTrivia(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken
            );

        node = ApplyResult(node, (node.WithLeadingTrivia(leading), leadingChanged));
        node = ReformatConstructorStructure(node);

        // Measure only lines a remaining operation can shorten, in body/initializer/arguments/parameters/name order.
        // An unavoidable overlong child interior must not cause unrelated header wrapping.
        if (
            node.Initializer is { } initializer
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

        node = VisitChild(node, node.Initializer?.ArgumentList, Visit);
        node = ReformatConstructorStructure(node);
        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatConstructorStructure(node);

        if (
            node.Modifiers.Count > 0
            && node.Identifier
                .GetPreviousToken()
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
            node = VisitChild(node, node.ParameterList, VisitDeclarationChild);
        }

        ConstructorDeclarationSyntax visited = VisitAttributeHostChildren(node);
        ConstructorDeclarationSyntax result = ReformatConstructorStructure(visited);
        result = VisitChild(result, result.ParameterList, VisitDeclarationChild);

        if (result.Initializer is not null)
        {
            result = VisitChild(result, result.Initializer.ArgumentList, VisitDeclarationChild);
            result = ReformatConstructorStructure(result);
        }

        // Actual descendant expansion can change the header and list baselines. Revisit only after
        // applying those owned placements; this never previews or bulk-shifts child interiors.
        return ReferenceEquals(result, visited) ? visited : VisitAttributeHostChildren(result);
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

        if (
            node.ExpressionBody is { } expression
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
    private ConstructorDeclarationSyntax ReformatConstructorExpression(
        ConstructorDeclarationSyntax node,
        bool expandForWidth = false
    )
    {
        ArrowExpressionClauseSyntax clause = node.ExpressionBody!;
        SyntaxNode header = node.GetLastHeaderSyntaxNode();

        bool leading =
            clause.ArrowToken.IsLeading(_cancellationToken)
            || node.HasSeparatedInitializer(_cancellationToken)
            || (
                clause.ArrowToken.HasLeadingTrivia
                && clause.ArrowToken.LeadingTrivia.Span.IsMultiline(node.SyntaxTree, _cancellationToken)
            )
            || (
                header.HasTrailingTrivia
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
        node = (TypeParameterListSyntax)VisitDeclarationChild(node);
        uint indentCount = _indentationWalker.GetIndentCount(node);

        (TypeParameterListSyntax normalized, bool changed) =
            node.Reformat(_formattingOptions, indentCount, false, _newLine, _cancellationToken);

        ChangesApplied |= changed;

        // Required normalization preserves single-line lists, so their original token still identifies the current host line.
        if (
            normalized.LessThanToken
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

            ChangesApplied |= changed;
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
        node = (ParameterListSyntax)VisitDeclarationChild(node);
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

        if (
            normalized.Parameters.Count > 0
            && normalized.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                normalized.CloseParenToken.Span,
                normalized.SyntaxTree,
                _cancellationToken
            )
            && (
                node.Parent is MemberDeclarationSyntax or LocalFunctionStatementSyntax
                    ? node.Parent.IsMaxLineLengthExceeded(
                        _formattingOptions,
                        node.OpenParenToken,
                        _cancellationToken
                    )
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
    /// Normalizes clause-owned boundaries across all hosts and delegates supplied types through direct constraints.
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
        if (
            !normalized.Span.IsMultiline(normalized.SyntaxTree, _cancellationToken)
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

            ChangesApplied |= changed;
        }

        _indentationWalker.UpdateKey(node, normalized);

        for (int index = 0; index < normalized.Constraints.Count; index++)
        {
            normalized = VisitChild(normalized, normalized.Constraints[index], Visit);
        }

        return NormalizeConstraintClause(normalized);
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
        node = (TypeParameterConstraintClauseSyntax)JoinSuppliedTypes(node);

        (TypeParameterConstraintClauseSyntax normalized, bool changed) =
            node.Reformat(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                false,
                _newLine,
                _cancellationToken
            );

        ChangesApplied |= changed;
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

        return ApplyResult(node, (normalized, changed));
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
            node = reconcile(ApplyResult(node, (expanded, changed)));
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
    private TNode VisitConstraintClauses<TNode>(TNode node, Func<TNode, TNode> reconcile)
        where TNode : SyntaxNode
    {
        for (
            int index = node.ChildNodes().OfType<TypeParameterConstraintClauseSyntax>().Count() - 1;
            index >= 0;
            index--
        )
        {
            // Fetch each sibling from the latest host snapshot, after any preceding reconciliation.
            TypeParameterConstraintClauseSyntax clause =
                node.ChildNodes().OfType<TypeParameterConstraintClauseSyntax>().ElementAt(index);

            TypeParameterConstraintClauseSyntax visited = (TypeParameterConstraintClauseSyntax)Visit(clause)!;

            if (!ReferenceEquals(clause, visited))
            {
                node = ApplyResult(node, (node.ReplaceNode(clause, visited), true));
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
    public override SyntaxNode? VisitArgumentList(ArgumentListSyntax node) => ReformatArgumentList(node, Visit);

    /// <summary>Formats this value list before applying the direct-entry operation selected by its owner.</summary>
    /// <example>A default-value <c>nameof(T)</c> can chop while its enclosing declaration still retains supplied-type width priority.</example>
    private ArgumentListSyntax ReformatArgumentList(
        ArgumentListSyntax node,
        Func<SyntaxNode, SyntaxNode?> visitEntry
    )
    {
        node = (ArgumentListSyntax)JoinSuppliedTypes(node);
        uint indent = _indentationWalker.GetIndentCount(node);

        (ArgumentListSyntax normalized, bool changed) =
            node.Reformat(_formattingOptions, indent, false, _newLine, _cancellationToken);

        ChangesApplied |= changed;

        if (
            normalized.Arguments.Count > 0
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
            )
        )
        {
            (normalized, changed) =
                normalized.Reformat(_formattingOptions, indent, true, _newLine, _cancellationToken);

            ChangesApplied |= changed;
        }

        _indentationWalker.UpdateKey(node, normalized);
        ArgumentListSyntax visited = VisitDirectChildren(normalized, visitEntry);
        _indentationWalker.UpdateKey(normalized, visited);

        // A nested list or block can introduce the list's first line break. Normalize this owner's
        // boundaries only after that edit, then let children resolve their resulting structural levels.
        (ArgumentListSyntax result, bool resultChanged) =
            visited.Reformat(_formattingOptions, indent, false, _newLine, _cancellationToken);

        ChangesApplied |= resultChanged;
        _indentationWalker.UpdateKey(visited, result);

        return resultChanged ? VisitDirectChildren(result, visitEntry) : visited;
    }

    /// <summary>Runs base-list joins, required child reconciliation, entry chopping, then direct-owner argument width requests.</summary>
    /// <example>With default options at declaration level zero:
    /// <code>
    /// // Before:
    /// class C :
    ///     IFirst, ISecond { }
    /// // After (parent boundaries retained):
    /// class C :
    ///     IFirst,
    ///     ISecond { }
    /// </code></example>
    public override SyntaxNode? VisitBaseList(BaseListSyntax node) => ReformatBaseList(node, includeWidth: true);

    /// <summary>
    /// Composes only direct base entries, preserving the actual declaration context after each edit.
    /// Joins precede multiline classification; argument width waits until entry chopping has been reconciled.
    /// The declaration schedules this operation after its available earlier width steps.
    /// </summary>
    /// <example>At a parent-established leading colon with default options:
    /// <code>
    /// // Before:
    /// class C(int value)
    ///     : B
    ///         (value), IMarker { }
    /// // After:
    /// class C(int value)
    ///     : B(value), IMarker { }
    /// </code>
    /// The child join removes the multiline trigger before the base list chooses its shape.</example>
    private BaseListSyntax ReformatBaseList(BaseListSyntax node, bool includeWidth, bool includeTypeWidth = true)
    {
        uint continuation = _indentationWalker.GetIndentCount(node.Parent) + 1;

        bool leading =
            !node.ColonToken.GetPreviousToken().Span.ConnectsOnTheSameLineWith(
                node.ColonToken.Span,
                node.SyntaxTree,
                _cancellationToken
            );

        node = ApplyBaseListResult(node, node.JoinFirstBaseType(leading, _cancellationToken));
        node = VisitBaseEntries(node, includeWidth: false);
        node = Normalize(node, expandForWidth: false);
        node = VisitBaseEntries(node, includeWidth: false);

        if (includeWidth)
        {
            if ((node.Parent ?? node).IsMaxLineLengthExceeded(_formattingOptions, node.ColonToken, _cancellationToken))
            {
                node = Normalize(node, expandForWidth: true);
            }

            node = VisitBaseEntries(node, includeWidth: true, includeTypeWidth);
            node = Normalize(node, expandForWidth: false);
            node = VisitBaseEntries(node, includeWidth: false);
        }

        return node;

        BaseListSyntax Normalize(BaseListSyntax current, bool expandForWidth) =>
            ApplyBaseListResult(
                current,
                current.Reformat(
                    _formattingOptions,
                    continuation,
                    leading,
                    expandForWidth,
                    _newLine,
                    _cancellationToken
                )
            );
    }

    /// <summary>Visits each direct entry through its owner; the base list never inspects argument interiors.</summary>
    /// <example>With includeWidth = false and entry level 1:
    /// <code>
    /// // Before:
    /// class C(int value)
    ///     : B(value,
    /// value) { }
    /// // After:
    /// class C(int value)
    ///     : B(
    ///         value,
    ///         value
    ///     ) { }
    /// </code></example>
    private BaseListSyntax VisitBaseEntries(BaseListSyntax node, bool includeWidth, bool includeTypeWidth = true)
    {
        for (int index = 0; index < node.Types.Count; index++)
        {
            BaseTypeSyntax entry = node.Types[index];

            BaseTypeSyntax visited =
                entry is PrimaryConstructorBaseTypeSyntax primary
                    ? ReformatPrimaryBase(primary, includeWidth, includeTypeWidth)
                    : (BaseTypeSyntax)(
                        includeWidth && includeTypeWidth
                            ? Visit(entry)
                            : NormalizeSuppliedTypes(entry)
                    )!;

            if (!ReferenceEquals(entry, visited))
            {
                node = ApplyBaseListResult(node, (node.WithTypes(node.Types.Replace(entry, visited)), true));
            }
        }

        return node;
    }

    /// <summary>
    /// Applies actual base-list edits in its direct declaration context so moved entries resolve D + 1,
    /// independently of an inline colon's inherited component baseline. Preserves the declaration's baseline.
    /// </summary>
    /// <example>Applying a base-list chopping result at declaration level zero:
    /// <code>
    /// // Before:
    /// class
    ///     C : IFirst, ISecond, IThird { }
    /// // After:
    /// class
    ///     C : IFirst,
    ///     ISecond,
    ///     IThird { }
    /// </code>
    /// All separated entries use level 1, independently of the continued name.</example>
    private BaseListSyntax ApplyBaseListResult(BaseListSyntax node, (BaseListSyntax Node, bool Changed) result)
    {
        if (!result.Changed)
        {
            return node;
        }

        if (node.Parent is BaseTypeDeclarationSyntax declaration)
        {
            // Retain only the current direct host snapshot, not an earlier tree or an ancestor preview.
            BaseTypeDeclarationSyntax updated =
                ApplyResult(declaration, (declaration.WithBaseList(result.Node), true));

            return updated.BaseList!;
        }

        return ApplyResult(node, result);
    }

    /// <summary>Normalizes the primary-base attachment before delegating argument interiors to their direct owner.</summary>
    /// <example>With default options:
    /// <code>
    /// // Before:
    /// class C(int value) : B
    ///     (value) { }
    /// // After:
    /// class C(int value) : B(value) { }
    /// // Before (protected opener):
    /// class C(int value) : B // guard
    /// (value) { }
    /// // After:
    /// class C(int value) : B // guard
    ///     (value) { }
    /// </code></example>
    public override SyntaxNode? VisitPrimaryConstructorBaseType(PrimaryConstructorBaseTypeSyntax node) =>
        ReformatPrimaryBase(node, includeWidth: true);

    /// <summary>
    /// Reconciles attachment and argument-list shape at the entry's current baseline.
    /// Width is requested only by the scheduled direct-owner path; type interiors stay delegated.
    /// </summary>
    /// <example>At entry level 1 with default options:
    /// <code>
    /// // Before:
    /// class C(int value)
    ///     : B
    ///         (value,
    /// value) { }
    /// // After:
    /// class C(int value)
    ///     : B(
    ///         value,
    ///         value
    ///     ) { }
    /// </code></example>
    private PrimaryConstructorBaseTypeSyntax ReformatPrimaryBase(
        PrimaryConstructorBaseTypeSyntax node,
        bool includeWidth,
        bool includeTypeWidth = true
    )
    {
        uint indent = _indentationWalker.GetIndentCount(node);
        node = ApplyResult(node, node.Reformat(_formattingOptions, indent, _newLine, _cancellationToken));
        node = VisitChild(node, node.Type, NormalizeSuppliedTypes);
        node = VisitChild(node, node.ArgumentList, includeWidth ? Visit : VisitDeclarationChild);
        node = VisitChild(node, node.Type, includeWidth && includeTypeWidth ? Visit : NormalizeSuppliedTypes);

        return ApplyResult(node, node.Reformat(_formattingOptions, indent, _newLine, _cancellationToken));
    }

    /// <summary>Completes base-entry and value-argument width while the declaration retains priority over supplied types.</summary>
    /// <example>A long declaration type-parameter list can split next and leave <c>List&lt;int&gt;</c> compact.</example>
    private SyntaxNode ReformatBaseListWidth(SyntaxNode node) =>
        ReformatBaseList((BaseListSyntax)node, includeWidth: true, includeTypeWidth: false);

    public override SyntaxNode VisitInterfaceDeclaration(InterfaceDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitInterface)!;

    /// <summary>
    /// Establishes interface-owned constraint starts before visiting supported children, then schedules shared
    /// section/clause/base-list/type-parameter width processing. Other interface boundaries stay authored; width uses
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
    private SyntaxNode VisitInterface(InterfaceDeclarationSyntax node)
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

        result = VisitChild(result, result.BaseList, ReformatBaseListWidth);
        result = ReformatInterfaceStructure(result);
        result = VisitChild(result, result.TypeParameterList, Visit);
        result = ReformatInterfaceStructure(result);
        result = VisitChild(result, result.BaseList, Visit);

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
        bool joinsChanged = false;

        InterfaceDeclarationSyntax joined =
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
                node.ReformatConstraintSection(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(node.Identifier),
                    _newLine,
                    _cancellationToken
                )
            );

        return NormalizeConstraintClauses(node);
    }

    /// <summary>Settles base-child joins before record attribute and constraint placement classify the header.</summary>
    /// <example>
    /// <code><![CDATA[
    /// // Before:
    /// record C<T>() : B
    ///     (1) where T : class;
    /// // After:
    /// record C<T>() : B(1) where T : class;
    /// ]]></code></example>
    public override SyntaxNode VisitRecordDeclaration(RecordDeclarationSyntax node)
    {
        node = VisitChild(node, node.BaseList, VisitDeclarationChild);

        return VisitAttributeHost(ReformatAttributeHost(node), VisitRecord)!;
    }

    /// <summary>
    /// Places record-class and record-struct constraint sections without acquiring other record header/body rules.
    /// Completes supported children before width, then requests section, clause, base-list, positional-list, and generic-list steps.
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
    private SyntaxNode VisitRecord(RecordDeclarationSyntax node)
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

        result = VisitChild(result, result.BaseList, ReformatBaseListWidth);
        result = ReformatRecordStructure(result);
        result = VisitChild(result, result.ParameterList, Visit);
        result = ReformatRecordStructure(result);
        result = VisitChild(result, result.TypeParameterList, Visit);
        result = ReformatRecordStructure(result);
        result = VisitChild(result, result.BaseList, Visit);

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
        bool joinsChanged = false;

        RecordDeclarationSyntax joined =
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

        node = ApplyRecordResult(node, (joined, joinsChanged));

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

        _indentationWalker.UpdateKey(node, result.Node);
        ChangesApplied = true;

        return result.Node;
    }

    // As for constructors, normalize attributes before the method corrects leading indentation and measures width.
    public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax node) =>
        VisitAttributeHost(NormalizeAttributeHost(node), VisitMethod)!;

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
    private SyntaxNode VisitMethod(MethodDeclarationSyntax node)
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
        result = VisitChild(result, result.ReturnType, FormatSuppliedTypes);
        result = VisitChild(result, result.ExplicitInterfaceSpecifier, FormatSuppliedTypes);
        result = ReformatMethodStructure(result);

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
            TypeSyntax or ExplicitInterfaceSpecifierSyntax => NormalizeSuppliedTypes(node),
            BaseListSyntax bases => ReformatBaseList(bases, includeWidth: false),
            AttributeListSyntax attributes =>
                VisitDeclarationChild(
                    attributes,
                    current =>
                        current.Reformat(
                            _formattingOptions,
                            _indentationWalker.GetIndentCount(current),
                            false,
                            _newLine,
                            _cancellationToken
                        ),
                    base.VisitAttributeList
                ),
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
    private TNode VisitChild<TNode>(
        TNode node,
        SyntaxNode? child,
        Func<SyntaxNode, SyntaxNode?> visit
    ) where TNode : SyntaxNode
    {
        if (child is null)
        {
            return node;
        }

        SyntaxNode visited = visit(child)!;

        return
            ReferenceEquals(child, visited)
                ? node
                : ApplyResult(node, (node.ReplaceNode(child, visited), true));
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
        node = (TNode)JoinSuppliedTypes(node);
        (TNode normalized, bool changed) = normalize(node);

        ChangesApplied |= changed;
        _indentationWalker.UpdateKey(node, normalized);
        bool containingAttributes = node is ParameterListSyntax or TypeParameterListSyntax;

        TNode visited =
            containingAttributes
                ? VisitDirectChildren(normalized, NormalizeListEntry)
                : node is ArgumentListSyntax
                    ? (TNode)NormalizeSuppliedTypes(normalized)
                    : (TNode)visitChildren(normalized)!;

        _indentationWalker.UpdateKey(normalized, visited);

        // A descendant can introduce the list's first break while shortening the opener line.
        // Settle required list shape independently of the host's later width fallback.
        (TNode result, bool resultChanged) = normalize(visited);

        ChangesApplied |= resultChanged;
        _indentationWalker.UpdateKey(visited, result);

        if (!resultChanged && !containingAttributes)
        {
            return visited;
        }

        TNode revisited =
            containingAttributes
                ? VisitDirectChildren(result, FormatListEntryAttributes)
                : (TNode)visitChildren(result)!;

        _indentationWalker.UpdateKey(result, revisited);
        (TNode final, bool finalChanged) = normalize(revisited);
        ChangesApplied |= finalChanged;
        _indentationWalker.UpdateKey(revisited, final);

        return
            !finalChanged
                ? revisited
                : containingAttributes
                    ? VisitDirectChildren(final, FormatListEntryAttributes)
                    : (TNode)visitChildren(final)!;
    }

    /// <summary>Places a direct entry's attributes and normalizes supplied types before the containing list reconciles shape.</summary>
    /// <example>A multiline parameter attribute separates its parameter code before the parameter list places all entries.</example>
    private SyntaxNode NormalizeListEntry(SyntaxNode node) =>
        VisitDirectChildren(
            ReformatAttributeHost(node),
            child =>
                child switch
                {
                    AttributeListSyntax => VisitDeclarationChild(child),
                    EqualsValueClauseSyntax => FormatValueArguments(child),
                    _ => NormalizeSuppliedTypes(child)
                }
        );

    /// <summary>Completes entry attribute width after the containing list's placement, keeping supplied-type width with its owner.</summary>
    /// <example>An attribute can expand on a parameter's established entry line without prematurely chopping its generic type.</example>
    private SyntaxNode FormatListEntryAttributes(SyntaxNode node) =>
        VisitAttributeHost(ReformatAttributeHost(node), NormalizeListEntry)!;

    /// <summary>Completes value-argument operations in a default expression without deciding supplied-type width.</summary>
    /// <example>An overlong <c>nameof(System.Tuple&lt;int&gt;)</c> splits its parentheses before the parameter list reconciles shape.</example>
    private SyntaxNode FormatValueArguments(SyntaxNode node) =>
        node switch
        {
            ArgumentListSyntax arguments => ReformatArgumentList(arguments, FormatValueArguments),
            TypeSyntax => NormalizeSuppliedTypes(node),
            _ => VisitDirectChildren(node, FormatValueArguments)
        };

    public override SyntaxNode VisitDelegateDeclaration(DelegateDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitDelegate)!;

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
    private SyntaxNode VisitDelegate(DelegateDeclarationSyntax node)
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
        node = VisitChild(node, node.ReturnType, FormatSuppliedTypes);
        node = ReformatDelegateStructure(node);

        return
            ReferenceEquals(node, beforeWidth)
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
    private DelegateDeclarationSyntax ReformatDelegateStructure(DelegateDeclarationSyntax node)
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
                    _newLine,
                    _cancellationToken
                )
            );

        return NormalizeConstraintClauses(node);
    }

    public override SyntaxNode? VisitLocalFunctionStatement(LocalFunctionStatementSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitLocalFunction);

    /// <summary>
    /// Applies local-function-owned section and attribute placement before children and reconciles actual child edits.
    /// Normalizes direct lists after descendant edits and resolves resulting section/child baselines before width steps.
    /// Keeps the statement baseline across replacement snapshots; other local-function placement stays untouched.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code><![CDATA[
    /// // Before:
    ///         void Local<T>()
    /// where T : class { }
    /// // After:
    ///         void Local<T>()
    ///             where T : class { }
    /// ]]></code></example>
    private SyntaxNode? VisitLocalFunction(LocalFunctionStatementSyntax node)
    {
        LocalFunctionStatementSyntax normalized = ReformatLocalFunctionStructure(node);

        // Actual ref, attribute, default-value and body descendants can remove width pressure.
        // Only the coordinated direct lists and clauses defer width; nested declarations retain their own phases.
        LocalFunctionStatementSyntax visited = VisitLocalFunctionChildren(normalized);
        _indentationWalker.UpdateKey(normalized, visited);

        // Shared child traversal settles required list shape; reconcile section and attribute placement before width.
        LocalFunctionStatementSyntax reconciled = ReformatLocalFunctionStructure(visited);

        if (!ReferenceEquals(reconciled, visited))
        {
            LocalFunctionStatementSyntax revisited = VisitLocalFunctionChildren(reconciled);
            _indentationWalker.UpdateKey(reconciled, revisited);
            reconciled = revisited;
        }

        LocalFunctionStatementSyntax result = ReformatLocalFunctionWidth(reconciled);
        result = VisitChild(result, result.ReturnType, FormatSuppliedTypes);
        result = ReformatLocalFunctionStructure(result);

        return ReferenceEquals(result, reconciled) ? reconciled : VisitLocalFunctionChildren(result);
    }

    /// <summary>
    /// Traverses local-function children while the host schedules direct-list and clause width processing.
    /// Supported descendants still run their own visitors, including nested constrained and unconstrained functions.
    /// </summary>
    /// <example>At max_line_length = 38, this placed section fits and the lists stay inline:
    /// <code><![CDATA[
    ///         void Local<T>(int value)
    ///             where T : class, new() { }
    /// ]]></code></example>
    private LocalFunctionStatementSyntax VisitLocalFunctionChildren(LocalFunctionStatementSyntax node)
    {
        bool changed = false;

        LocalFunctionStatementSyntax visited =
            node.ReplaceNodes(
                node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
                (child, _) =>
                {
                    SyntaxNode result = VisitDeclarationChild(child);
                    changed |= !ReferenceEquals(child, result);

                    return result;
                }
            );

        // ReplaceNodes can detach unchanged syntax; that bookkeeping must not create another diagnostic.
        return ApplyResult(node, (visited, changed));
    }

    /// <summary>
    /// Tries section placement, right-to-left clause expansion, parameters, then type parameters on the actual declaration.
    /// Shared section, clause and list owners decide expansion within the current declaration's token bounds.
    /// No method-only body movement, opener joining, or name/return-type splitting is enabled.
    /// </summary>
    /// <example>At max_line_length = 38, with default indentation and statement level 2:
    /// <code><![CDATA[
    /// // Before:
    ///         void Local<T>(int value) where T : class, new() { }
    /// // After:
    ///         void Local<T>(int value)
    ///             where T : class, new() { }
    /// ]]></code></example>
    private LocalFunctionStatementSyntax ReformatLocalFunctionWidth(LocalFunctionStatementSyntax node)
    {
        node =
            VisitConstraintSection(
                node,
                node.ConstraintClauses,
                _indentationWalker.GetIndentCount(node.Identifier) + 1,
                ReformatLocalFunctionStructure
            );

        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatLocalFunctionStructure(node);
        node = VisitChild(node, node.TypeParameterList, Visit);
        node = ReformatLocalFunctionStructure(node);
        node = VisitChild(node, node.ParameterList, VisitDeclarationChild);

        // List expansion can require a section move. Resolve the resulting clause context before final width checks.
        node = NormalizeConstraintClauses(node);

        return VisitConstraintClauses(node, ReformatLocalFunctionStructure);
    }

    /// <summary>
    /// Applies shared clause joins, section starts, required clause normalization and attribute separation.
    /// Other header/body boundaries and constraint interiors remain unchanged.
    /// The section baseline comes from the declaration name's structural start, never a descendant closing line.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code><![CDATA[
    /// // Before:
    ///         [System.Obsolete] void Local<T>()
    /// where T : class { }
    /// // After:
    ///         [System.Obsolete]
    ///         void Local<T>()
    ///             where T : class { }
    ///
    /// // Before:
    ///         void Local<T>()
    ///             where T
    ///                 : // guard
    ///                 class { }
    /// // After (unchanged, Changed = false):
    ///         void Local<T>()
    ///             where T
    ///                 : // guard
    ///                 class { }
    /// ]]></code>
    /// A comment guards the colon/first-constraint join without adding an indentation level.</example>
    private LocalFunctionStatementSyntax ReformatLocalFunctionStructure(LocalFunctionStatementSyntax node)
    {
        bool joinsChanged = false;

        LocalFunctionStatementSyntax joined =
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
        SyntaxToken firstHeader = node.Modifiers.Count > 0 ? node.Modifiers[0] : node.ReturnType.GetFirstToken();

        node =
            ApplyResult(
                node,
                node.ReformatConstraintSection(
                    node.ConstraintClauses,
                    firstHeader,
                    node.ParameterList,
                    _indentationWalker.GetIndentCount(node.Identifier) + 1,
                    _formattingOptions,
                    _newLine,
                    _cancellationToken
                )
            );

        // Clause interiors use the settled sibling starts, not the preceding clause's continuation level.
        node = NormalizeConstraintClauses(node);

        return ApplyResult(
            node,
            node.ReformatAttributePlacement(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
                _newLine,
                _cancellationToken
            )
        );
    }

    public override SyntaxNode VisitStructDeclaration(StructDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitStruct)!;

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
    private SyntaxNode VisitStruct(StructDeclarationSyntax node)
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
    /// Applies section placement, rightmost clauses, base-list entries, primary-constructor parameters, then type parameters.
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

        node = VisitChild(node, node.BaseList, ReformatBaseListWidth);
        node = ReformatStructStructure(node);
        node = VisitChild(node, node.ParameterList, Visit);
        node = ReformatStructStructure(node);
        node = VisitChild(node, node.TypeParameterList, Visit);
        node = ReformatStructStructure(node);
        node = VisitChild(node, node.BaseList, Visit);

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
        _indentationWalker.UpdateKey(node, result.Node);

        return result.Node;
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

        node = VisitChild(node, node.ReturnType, NormalizeSuppliedTypes);
        node = VisitChild(node, node.ExplicitInterfaceSpecifier, NormalizeSuppliedTypes);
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
    private MethodDeclarationSyntax ReformatMethodStructure(MethodDeclarationSyntax node)
    {
        node = ReformatMethodConstraintJoins(node);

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
            if (
                !multilineRequired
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
            if (
                !leadingArrowToken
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
                    )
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
                    )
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
                    (TypeParameterConstraintClauseSyntax joined, bool clauseChanged) =
                        clause.JoinFirstConstraint(_cancellationToken);

                    changed |= clauseChanged;

                    return joined;
                }
            );

        return ApplyResult(node, (normalized, changed));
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

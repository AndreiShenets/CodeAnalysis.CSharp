using System;
using System.Collections.Generic;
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
    private bool _deferAttributeWidth;

    internal bool DoAnalysisOnly { get; init; }
    internal bool ChangesApplied { get; set; }
    internal TextSpan? FilterSpan { get; init; }
    internal List<SyntaxNode> DiagnosticOwners { get; } = [];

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

    /// <summary>
    /// Analysis collects diagnostic owners at their original locations within FilterSpan and clears each
    /// node's change flag before continuing, so child changes do not mark enclosing nodes.
    /// Formatting returns rewritten syntax; nodes with parser diagnostics remain unchanged.
    /// </summary>
    /// <example>
    /// An unchanged outer namespace containing two changed inner namespaces reports both inner nodes.
    /// A changed outer namespace skips both inner branches and reports only itself.
    /// </example>
    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (node is null || node.ContainsDiagnostics)
        {
            return node;
        }

        if (!DoAnalysisOnly)
        {
            // Rewrite path is always full-traversal
            return base.Visit(node);
        }

        if (FilterSpan is not null && !node.FullSpan.IntersectsWith(FilterSpan.Value))
        {
            return node;
        }

        // For analysis only we don't care about new nodes, only flags and diagnostic owners matter.
        _ = base.Visit(node);

        if (ChangesApplied
            && (
                FilterSpan is null
                || node.Span.IntersectsWith(FilterSpan.Value)
            )
        )
        {
            DiagnosticOwners.Add(node);
        }

        ChangesApplied = false;

        return node;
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
    private SyntaxNode? VisitAttributeHost<TNode>(TNode node, Func<TNode, SyntaxNode?> visitHost) where TNode : SyntaxNode
    {
        if (node.GetAttributeLists().Count == 0)
        {
            return visitHost(node);
        }

        TNode visited = (TNode)visitHost(node)!;
        _indentationWalker.UpdateKey(node, visited);
        TNode result = ReformatAttributeHost(visited);

        if (!_deferAttributeWidth)
        {
            // Measure attribute interiors after host placement unless the containing host schedules width.
            for (int index = result.GetAttributeLists().Count - 1; index >= 0; index--)
            {
                AttributeListSyntax list = result.GetAttributeLists()[index];
                AttributeListSyntax formatted = ReformatLegacyAttributeList(list);
                if (!ReferenceEquals(list, formatted))
                {
                    result = ApplyResult(result, (result.ReplaceNode(list, formatted), true));
                    result = ReformatAttributeHost(result);
                }
            }
        }

        return ReferenceEquals(result, visited) ? visited : visitHost(result);
    }

    /// <summary>
    /// Establishes root entry starts before attribute width decisions and supported child visits.
    /// The root extension owns exterior placement; attribute-list and other child interiors retain their owners.
    /// Ordinary traversal reaches each child's formatter after root placement, then root layout reconciles
    /// gaps required by expanded children. Analysis checks only the original root layout.
    /// </summary>
    /// <example>With max_line_length = 49, separation avoids unnecessary attribute expansion:
    /// <code>
    /// // Before:
    /// using System; [assembly: System.CLSCompliant(true)] class A { }
    /// // After:
    /// using System;
    ///
    /// [assembly: System.CLSCompliant(true)]
    ///
    /// class A { }
    /// </code></example>
    /// <example>Child expansion requires a root-owned gap:
    /// <code>
    /// // Before:
    /// namespace N { struct A { } }
    /// struct B { }
    /// // After:
    /// namespace N
    /// {
    ///     struct A { }
    /// }
    ///
    /// struct B { }
    /// </code></example>
    public override SyntaxNode VisitCompilationUnit(CompilationUnitSyntax node) =>
        VisitTwice(
            node,
            current => current.ReformatLayout(_formattingOptions, _newLine, _cancellationToken),
            current => (CompilationUnitSyntax)base.VisitCompilationUnit(current)!
        );

    /// <summary>
    /// Establishes namespace-owned placement before name and entry interiors, then reconciles spacing after
    /// actual child changes. Nested namespace expansion can make a previously compact member require sibling gaps.
    /// </summary>
    /// <example>With default options:
    /// <code>
    /// // Before:
    /// namespace Outer { namespace Inner { struct S { } } }
    /// // After:
    /// namespace Outer
    /// {
    ///     namespace Inner
    ///     {
    ///         struct S { }
    ///     }
    /// }
    /// </code></example>
    public override SyntaxNode VisitNamespaceDeclaration(NamespaceDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (NamespaceDeclarationSyntax)base.VisitNamespaceDeclaration(current)!
        );

    public override SyntaxNode VisitFileScopedNamespaceDeclaration(FileScopedNamespaceDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (FileScopedNamespaceDeclarationSyntax)base.VisitFileScopedNamespaceDeclaration(current)!
        );

    public override SyntaxNode VisitUsingDirective(UsingDirectiveSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (UsingDirectiveSyntax)base.VisitUsingDirective(current)!
        );

    public override SyntaxNode VisitExternAliasDirective(ExternAliasDirectiveSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (ExternAliasDirectiveSyntax)base.VisitExternAliasDirective(current)!
        );

    /// <summary>
    /// Formats owned layout before child traversal and reconciles it afterward, transferring indentation
    /// context across replacements. Analysis stops at an owned change and never runs reconciliation.
    /// The formatter receives each current snapshot; formatting decisions remain in syntax-class extensions.
    /// </summary>
    /// <example>
    /// For the compilation unit, calls its layout formatter, visits direct children, then calls its layout
    /// formatter on the visited root. Analysis checks the original root, visiting children only when unchanged.
    /// </example>
    private TSyntaxNode VisitTwice<TSyntaxNode>(
        TSyntaxNode node,
        Func<TSyntaxNode, (TSyntaxNode NewNode, bool Changed)> format,
        Func<TSyntaxNode, TSyntaxNode> visitBase
    )
        where TSyntaxNode : SyntaxNode
    {
        (TSyntaxNode newNode, bool changed) = format(node);

        if (changed)
        {
            ChangesApplied = true;

            if (DoAnalysisOnly)
            {
                return node;
            }
        }

        _indentationWalker.UpdateKey(node, newNode);

        TSyntaxNode visited = visitBase(newNode);

        if (DoAnalysisOnly)
        {
            return node;
        }

        _indentationWalker.UpdateKey(newNode, visited);

        (newNode, changed) = format(visited);

        ChangesApplied |= changed;

        _indentationWalker.UpdateKey(visited, newNode);

        return newNode;
    }

    public override SyntaxNode VisitEnumDeclaration(EnumDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (EnumDeclarationSyntax)base.VisitEnumDeclaration(current)!
        );

    public override SyntaxNode VisitEnumMemberDeclaration(EnumMemberDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (EnumMemberDeclarationSyntax)base.VisitEnumMemberDeclaration(current)!
        );

    public override SyntaxNode? VisitAccessorDeclaration(AccessorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitEventDeclaration(EventDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (FieldDeclarationSyntax)base.VisitFieldDeclaration(current)!
        );

    public override SyntaxNode? VisitEventFieldDeclaration(EventFieldDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitDestructorDeclaration(DestructorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitParameter(ParameterSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitTypeParameter(TypeParameterSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

    public override SyntaxNode? VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node) =>
        VisitAttributeHost(ReformatAttributeHost(node), VisitAttributeHostChildren);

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
                    SyntaxNode result = child is AttributeListSyntax ? VisitDeclarationChild(child) : Visit(child)!;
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
                    _formattingOptions, _indentationWalker.GetIndentCount(node), _newLine, _cancellationToken));

        node = NormalizeAttributeHost(node);

        return ApplyResult(
            node,
            node.ReformatAttributeSequence(
                _formattingOptions, _indentationWalker.GetIndentCount(node), _newLine, _cancellationToken));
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
                    _formattingOptions, _indentationWalker.GetIndentCount(node), _newLine, _cancellationToken));

        for (int index = 0; index < node.GetAttributeLists().Count; index++)
        {
            AttributeListSyntax list = node.GetAttributeLists()[index];
            (AttributeListSyntax normalized, bool changed) =
                list.Reformat(
                    _formattingOptions, _indentationWalker.GetIndentCount(list), false, _newLine, _cancellationToken);

            node = ApplyResult(node, (node.ReplaceNode(list, normalized), changed));
        }

        return ApplyResult(
            node,
            node.NormalizeAttributeSequence(
                _formattingOptions, _indentationWalker.GetIndentCount(node), _newLine, _cancellationToken));
    }

    /// <summary>
    /// Applies the list-owned pure formatter after parent placement, visits supported descendants,
    /// then reconciles the list-owned layout against the visited snapshot.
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
    public override SyntaxNode VisitAttributeList(AttributeListSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (AttributeListSyntax)base.VisitAttributeList(current)!
        );

    // Normalizes list boundaries and measures compact lists in their containing declaration's line context.
    private AttributeListSyntax ReformatLegacyAttributeList(AttributeListSyntax node)
    {
        AttributeListSyntax normalized = (AttributeListSyntax)VisitDeclarationChild(node);

        if (normalized.OpenBracketToken.Span.ConnectsOnTheSameLineWith(
                normalized.CloseBracketToken.Span,
                normalized.SyntaxTree,
                _cancellationToken
            )
            && (node.Parent ?? node).IsAttributeLineLengthExceeded(node, _formattingOptions, _cancellationToken))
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

    // Trivia normalization belongs to the explicit formatting operations, not ordinary traversal.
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
    private SyntaxNode VisitIndexer(IndexerDeclarationSyntax node)
    {
        IndexerDeclarationSyntax visited = VisitAttributeHostChildren(node);

        return ReferenceEquals(node, visited) ? visited : VisitChild(visited, visited.ParameterList, Visit);
    }

    public override SyntaxNode VisitClassDeclaration(ClassDeclarationSyntax node) =>
        node.ParameterList is null
            ? VisitClassChildren(node)
            : VisitTwice(
                node,
                current =>
                    current.ReformatPlacement(
                        _formattingOptions,
                        _indentationWalker.GetIndentCount(current),
                        _newLine,
                        _cancellationToken
                    ),
                VisitClassChildren
            );

    /// <summary>
    /// Visits primary parameters after earlier class placement and before the class identifier fallback.
    /// Uses actual child results, then ordinary complete traversal to format remaining children and rebase
    /// parameters after identifier movement. Every child retains its own formatting and width decisions.
    /// Analysis stops after a parameter diagnostic rather than visiting that child a second time.
    /// </summary>
    /// <example>With max_line_length = 30 after class-owned section and body placement:
    /// <code><![CDATA[
    /// // Before:
    /// public partial class C<T>(int first, int second)
    ///     where T : class
    /// { }
    /// // After:
    /// public partial class C<T>(
    ///     int first,
    ///     int second
    /// )
    ///     where T : class
    /// { }
    /// ]]></code>
    /// Parameter chopping is sufficient, so the class identifier and type parameters remain attached.</example>
    private ClassDeclarationSyntax VisitClassChildren(ClassDeclarationSyntax node)
    {
        int diagnosticCount = DiagnosticOwners.Count;
        node = VisitChild(node, node.ParameterList, Visit);

        if (DoAnalysisOnly && DiagnosticOwners.Count != diagnosticCount)
        {
            return node;
        }

        return VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (ClassDeclarationSyntax)base.VisitClassDeclaration(current)!
        );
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

    public override SyntaxNode VisitBlock(BlockSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (BlockSyntax)base.VisitBlock(current)!
        );

    public override SyntaxNode VisitConstructorDeclaration(ConstructorDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(current)!
        );

    /// <summary>
    /// Normalizes list-owned boundaries after parent placement, preserving entry interiors.
    /// Hosts complete earlier width steps before visiting this child; its extension measures the current opener line.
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
    public override SyntaxNode VisitTypeParameterList(TypeParameterListSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (TypeParameterListSyntax)base.VisitTypeParameterList(current)!
        );

    public override SyntaxNode VisitParameterList(ParameterListSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (ParameterListSyntax)base.VisitParameterList(current)!
        );

    public override SyntaxNode VisitConstructorInitializer(ConstructorInitializerSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ConstructorInitializerSyntax)base.VisitConstructorInitializer(current)!
        );

    /// <summary>
    /// Applies clause-owned layout before ordinary child traversal and reconciles it afterward.
    /// Hosts establish section placement; the clause extension owns normalization and width decisions.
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
    public override SyntaxNode VisitTypeParameterConstraintClause(TypeParameterConstraintClauseSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (TypeParameterConstraintClauseSyntax)base.VisitTypeParameterConstraintClause(current)!
        );

    /// <summary>
    /// Applies required clause layout before the host decides section/body placement, without a width fallback.
    /// Preserves clause starts, exterior trivia, and opaque interiors; the clause extension owns width decisions.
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
            node.ReformatStructure(
                _formattingOptions,
                _indentationWalker.GetIndentCount(node),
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
                node = ApplyResult(node, (node.ReplaceNode(clause, visited), true));
                node = reconcile(node);
            }
        }

        return node;
    }

    /// <summary>
    /// Schedules argument-list-owned layout around ordinary child traversal. The extension owns joining,
    /// normalization and width; shared bookkeeping preserves structural context across replacements.
    /// Analysis stops below a changed list and reports its original source location.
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
    public override SyntaxNode VisitArgumentList(ArgumentListSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ArgumentListSyntax)base.VisitArgumentList(current)!
        );

    /// <summary>
    /// Schedules owned base-list layout around ordinary child traversal. Shared replacement bookkeeping
    /// preserves the list's structural start and immediate-parent context for layout queries.
    /// Analysis stops below a changed owner; child interiors remain with their visitors.
    /// </summary>
    /// <example>At a parent-established leading colon:
    /// <code>
    /// // Before:
    /// interface I
    ///     : System.IDisposable, System.ICloneable, System.IComparable
    /// { }
    /// // After:
    /// interface I
    ///     : System.IDisposable,
    ///     System.ICloneable,
    ///     System.IComparable
    /// { }
    /// </code></example>
    public override SyntaxNode VisitBaseList(BaseListSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (BaseListSyntax)base.VisitBaseList(current)!
        );

    /// <summary>
    /// Schedules primary-base attachment around ordinary child traversal, preserving entry placement.
    /// The extension owns the type/opener boundary; type and argument-list interiors retain their own visitors.
    /// Analysis stops at an owned change and reports the original entry rather than visiting its replacement.
    /// </summary>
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
    public override SyntaxNode VisitPrimaryConstructorBaseType(PrimaryConstructorBaseTypeSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (PrimaryConstructorBaseTypeSyntax)base.VisitPrimaryConstructorBaseType(current)!
        );

    public override SyntaxNode VisitInterfaceDeclaration(InterfaceDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (InterfaceDeclarationSyntax)base.VisitInterfaceDeclaration(current)!
        );

    /// <summary>
    /// Schedules owned layout around ordinary child traversal for both RecordDeclaration and RecordStructDeclaration.
    /// Analysis stops below a changed owner; child interiors remain with their own formatters.
    /// </summary>
    /// <example>
    /// <code><![CDATA[
    /// // Before:
    /// record class C(int Value) { public int Other; };
    /// // After:
    /// record class C(int Value)
    /// {
    ///     public int Other;
    /// };
    /// ]]></code></example>
    public override SyntaxNode VisitRecordDeclaration(RecordDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (RecordDeclarationSyntax)base.VisitRecordDeclaration(current)!
        );

    public override SyntaxNode VisitArrowExpressionClause(ArrowExpressionClauseSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ArrowExpressionClauseSyntax)base.VisitArrowExpressionClause(current)!
        );

    public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            VisitMethodChildren
        );

    /// <summary>
    /// Applies the ordinary parameter visitor before generic width measures the method's current line.
    /// The shared child-replacement operation installs the actual parameter result in the method snapshot;
    /// ordinary traversal then reaches every child, including parameters at any resulting baselines.
    /// Analysis returns after an early parameter diagnostic to avoid reporting it again during ordinary traversal.
    /// </summary>
    /// <example>With max_line_length = 40 after method-owned body placement:
    /// <code><![CDATA[
    /// // Before:
    /// class C
    /// {
    ///     void M<T, U>(T firstParameter, U secondParameter)
    ///     { }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M<T, U>(
    ///         T firstParameter,
    ///         U secondParameter
    ///     )
    ///     { }
    /// }
    /// ]]></code></example>
    private MethodDeclarationSyntax VisitMethodChildren(MethodDeclarationSyntax node)
    {
        if (node.TypeParameterList is not null)
        {
            int diagnosticCount = DiagnosticOwners.Count;
            node = VisitChild(node, node.ParameterList, Visit);

            if (DoAnalysisOnly && DiagnosticOwners.Count != diagnosticCount)
            {
                return node;
            }
        }

        return (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
    }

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
    private TNode VisitChild<TNode>(TNode node, SyntaxNode? child, Func<SyntaxNode, SyntaxNode?> visit) where TNode : SyntaxNode
    {
        if (child is null)
        {
            return node;
        }

        SyntaxNode visited = visit(child)!;
        return ReferenceEquals(child, visited) ? node : ApplyResult(node, (node.ReplaceNode(child, visited), true));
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
        bool deferWidth = _deferAttributeWidth;
        bool containingAttributes = node is ParameterListSyntax;
        TNode visited;
        try
        {
            // Exterior attribute moves can make entries multiline. Establish their containing
            // list's actual placement before attribute-interior width uses the new baselines.
            _deferAttributeWidth |= containingAttributes;
            visited = (TNode)visitChildren(normalized)!;
        }
        finally
        {
            _deferAttributeWidth = deferWidth;
        }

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

        TNode revisited = (TNode)visitChildren(result)!;
        _indentationWalker.UpdateKey(result, revisited);
        (TNode final, bool finalChanged) = normalize(revisited);
        ChangesApplied |= finalChanged;
        _indentationWalker.UpdateKey(revisited, final);
        return finalChanged ? (TNode)visitChildren(final)! : revisited;
    }

    public override SyntaxNode VisitDelegateDeclaration(DelegateDeclarationSyntax node) =>
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (DelegateDeclarationSyntax)base.VisitDelegateDeclaration(current)!
        );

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
    private SyntaxNode VisitLocalFunction(LocalFunctionStatementSyntax node)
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
    private LocalFunctionStatementSyntax VisitLocalFunctionChildren(LocalFunctionStatementSyntax node) =>
        node.ReplaceNodes(
            node.ChildNodes().Where(static child => child is not TypeParameterConstraintClauseSyntax),
            (child, _) => VisitDeclarationChild(child)
        );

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
                    (TypeParameterConstraintClauseSyntax result, bool changed) = clause.JoinFirstConstraint(_cancellationToken);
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
        VisitTwice(
            node,
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker.GetIndentCount(current),
                    _newLine,
                    _cancellationToken
                ),
            current => (StructDeclarationSyntax)base.VisitStructDeclaration(current)!
        );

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

}

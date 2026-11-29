using System;
using System.Collections.Generic;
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
    /// Formatting returns rewritten syntax; nodes with parser errors remain unchanged.
    /// </summary>
    /// <example>
    /// An unchanged outer namespace containing two changed inner namespaces reports both inner nodes.
    /// A changed outer namespace skips both inner branches and reports only itself.
    /// </example>
    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        // A frozen node, at a compile error or in a suppressed region, is kept as written.
        if (node is null || node.ContainsParserErrors() || node.IsFrozen())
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
            static current => current.NormalizeInlineSpacing(),
            current => current.ReformatLayout(_formattingOptions, _indentationWalker, _newLine, _cancellationToken),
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
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (NamespaceDeclarationSyntax)base.VisitNamespaceDeclaration(current)!
        );

    public override SyntaxNode VisitFileScopedNamespaceDeclaration(FileScopedNamespaceDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FileScopedNamespaceDeclarationSyntax)base.VisitFileScopedNamespaceDeclaration(current)!
        );

    public override SyntaxNode VisitUsingDirective(UsingDirectiveSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (UsingDirectiveSyntax)base.VisitUsingDirective(current)!
        );

    public override SyntaxNode VisitExternAliasDirective(ExternAliasDirectiveSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ExternAliasDirectiveSyntax)base.VisitExternAliasDirective(current)!
        );

    public override SyntaxNode VisitEnumDeclaration(EnumDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (EnumDeclarationSyntax)base.VisitEnumDeclaration(current)!
        );

    public override SyntaxNode VisitEnumMemberDeclaration(EnumMemberDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (EnumMemberDeclarationSyntax)base.VisitEnumMemberDeclaration(current)!
        );

    public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FieldDeclarationSyntax)base.VisitFieldDeclaration(current)!
        );

    public override SyntaxNode VisitEventFieldDeclaration(EventFieldDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (EventFieldDeclarationSyntax)base.VisitEventFieldDeclaration(current)!
        );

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
    /// Supported descendants, including each attribute's argument list, are visited separately.</example>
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
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AttributeListSyntax)base.VisitAttributeList(current)!
        );

    // Trivia normalization belongs to the explicit formatting operations, not ordinary traversal.

    public override SyntaxToken VisitToken(SyntaxToken token) => token;

    public override SyntaxNode VisitClassDeclaration(ClassDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ClassDeclarationSyntax)base.VisitClassDeclaration(current)!
        );

    public override SyntaxNode VisitExtensionBlockDeclaration(ExtensionBlockDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ExtensionBlockDeclarationSyntax)base.VisitExtensionBlockDeclaration(current)!
        );

    public override SyntaxNode VisitRefType(RefTypeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RefTypeSyntax)base.VisitRefType(current)!
        );

    /// <summary>
    /// Places the type after <c>scoped</c> before visiting it, then reconciles after child changes such as the
    /// type becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         scoped
    ///         ref int alias = ref f;
    /// // After:
    ///         scoped
    ///             ref int alias = ref f;
    /// </code></example>
    public override SyntaxNode VisitScopedType(ScopedTypeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ScopedTypeSyntax)base.VisitScopedType(current)!
        );

    public override SyntaxNode VisitBlock(BlockSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (BlockSyntax)base.VisitBlock(current)!
        );

    /// <summary>
    /// Places the try block and immediate catch/finally clauses before visiting their interiors, then
    /// reconciles after child changes such as try-block expansion make the statement multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         try { M(); } catch { }
    /// // After:
    ///         try
    ///         {
    ///             M();
    ///         }
    ///         catch
    ///         { }
    /// </code></example>
    public override SyntaxNode VisitTryStatement(TryStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TryStatementSyntax)base.VisitTryStatement(current)!
        );

    /// <summary>
    /// Places the catch declaration start, filter start and block before visiting their interiors, then
    /// reconciles after child changes such as the filter becoming multiline.
    /// </summary>
    /// <example>With default options at clause level 2:
    /// <code>
    /// // Before:
    ///         catch (System.Exception) { }
    /// // After:
    ///         catch (System.Exception)
    ///         { }
    /// </code></example>
    public override SyntaxNode VisitCatchClause(CatchClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CatchClauseSyntax)base.VisitCatchClause(current)!
        );

    /// <summary>
    /// Places the catch declaration's type, name and closing parenthesis before visiting their interiors, then
    /// reconciles after child changes such as the type becoming multiline.
    /// </summary>
    /// <example>With default options at clause level 2:
    /// <code>
    /// // Before:
    ///         catch (System.Exception
    ///             e)
    /// // After:
    ///         catch (System.Exception e)
    /// </code></example>
    public override SyntaxNode VisitCatchDeclaration(CatchDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CatchDeclarationSyntax)base.VisitCatchDeclaration(current)!
        );

    /// <summary>
    /// Places the catch filter's parentheses and expression start before visiting the expression, then
    /// reconciles after child changes such as the expression becoming multiline.
    /// </summary>
    /// <example>With default options at filter level 3:
    /// <code>
    /// // Before:
    ///             when
    ///             (a)
    /// // After:
    ///             when (a)
    /// </code></example>
    public override SyntaxNode VisitCatchFilterClause(CatchFilterClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CatchFilterClauseSyntax)base.VisitCatchFilterClause(current)!
        );

    /// <summary>
    /// Places the finally block before visiting its interior, then reconciles after child changes.
    /// </summary>
    /// <example>With default options at clause level 2:
    /// <code>
    /// // Before:
    ///         finally { }
    /// // After:
    ///         finally
    ///         { }
    /// </code></example>
    public override SyntaxNode VisitFinallyClause(FinallyClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FinallyClauseSyntax)base.VisitFinallyClause(current)!
        );

    /// <summary>
    /// Places the if parentheses, condition start, embedded statement and else clause before visiting their
    /// interiors, then reconciles after child changes such as a condition becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         if (a) M(); else return;
    /// // After:
    ///         if (a)
    ///             M();
    ///         else
    ///             return;
    /// </code></example>
    public override SyntaxNode VisitIfStatement(IfStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (IfStatementSyntax)base.VisitIfStatement(current)!
        );

    /// <summary>
    /// Places the while parentheses, condition start and body before visiting their interiors, then reconciles
    /// after child changes such as the condition becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         while (a) continue;
    /// // After:
    ///         while (a)
    ///             continue;
    /// </code></example>
    public override SyntaxNode VisitWhileStatement(WhileStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (WhileStatementSyntax)base.VisitWhileStatement(current)!
        );

    /// <summary>
    /// Places the using keywords, parentheses, resource start and body before visiting their interiors, then
    /// reconciles after child changes such as the resource becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         using (var a = A()) a.M();
    /// // After:
    ///         using (var a = A())
    ///             a.M();
    /// </code></example>
    public override SyntaxNode VisitUsingStatement(UsingStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (UsingStatementSyntax)base.VisitUsingStatement(current)!
        );

    /// <summary>
    /// Places the lock parentheses, expression start and body before visiting their interiors, then reconciles
    /// after child changes such as the expression becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         lock (a) M();
    /// // After:
    ///         lock (a)
    ///             M();
    /// </code></example>
    public override SyntaxNode VisitLockStatement(LockStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (LockStatementSyntax)base.VisitLockStatement(current)!
        );

    /// <summary>
    /// Places the fixed parentheses, declaration start and body before visiting their interiors, then
    /// reconciles after child changes such as the declaration becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         fixed (int* p = a) *p = 0;
    /// // After:
    ///         fixed (int* p = a)
    ///             *p = 0;
    /// </code></example>
    public override SyntaxNode VisitFixedStatement(FixedStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FixedStatementSyntax)base.VisitFixedStatement(current)!
        );

    /// <summary>
    /// Starts the checked or unchecked block on its own line before visiting it, then reconciles after child
    /// changes.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         checked { }
    /// // After:
    ///         checked
    ///         { }
    /// </code></example>
    public override SyntaxNode VisitCheckedStatement(CheckedStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CheckedStatementSyntax)base.VisitCheckedStatement(current)!
        );

    /// <summary>
    /// Starts the unsafe block on its own line before visiting it, then reconciles after child changes.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         unsafe { }
    /// // After:
    ///         unsafe
    ///         { }
    /// </code></example>
    public override SyntaxNode VisitUnsafeStatement(UnsafeStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (UnsafeStatementSyntax)base.VisitUnsafeStatement(current)!
        );

    /// <summary>
    /// Places the do body, trailing while, condition start and terminator before visiting their interiors,
    /// then reconciles after child changes such as the condition becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         do continue; while (a);
    /// // After:
    ///         do
    ///             continue;
    ///         while (a);
    /// </code></example>
    public override SyntaxNode VisitDoStatement(DoStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (DoStatementSyntax)base.VisitDoStatement(current)!
        );

    /// <summary>
    /// Places the for header sections and body before visiting their interiors, then reconciles after
    /// child changes such as a header part becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         for (int i = 0; i &lt; n; i++) continue;
    /// // After:
    ///         for (int i = 0; i &lt; n; i++)
    ///             continue;
    /// </code></example>
    public override SyntaxNode VisitForStatement(ForStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ForStatementSyntax)base.VisitForStatement(current)!
        );

    /// <summary>
    /// Places the foreach keywords, header sections and body before visiting their interiors, then reconciles
    /// after child changes such as the type or source expression becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         foreach (var item in items) continue;
    /// // After:
    ///         foreach (var item in items)
    ///             continue;
    /// </code></example>
    public override SyntaxNode VisitForEachStatement(ForEachStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ForEachStatementSyntax)base.VisitForEachStatement(current)!
        );

    /// <summary>
    /// Places the deconstruction foreach keywords, header sections and body before visiting their interiors,
    /// then reconciles after child changes such as the variable or source expression becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         foreach (var (key, value) in pairs) continue;
    /// // After:
    ///         foreach (var (key, value) in pairs)
    ///             continue;
    /// </code></example>
    public override SyntaxNode VisitForEachVariableStatement(ForEachVariableStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ForEachVariableStatementSyntax)base.VisitForEachVariableStatement(current)!
        );

    /// <summary>
    /// Places the switch header, braces and whole sections before visiting their interiors, then reconciles
    /// after child changes such as a governing expression or section becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         switch (value) { case 1: break; default: return; }
    /// // After:
    ///         switch (value)
    ///         {
    ///             case 1: break;
    ///             default: return;
    ///         }
    /// </code></example>
    public override SyntaxNode VisitSwitchStatement(SwitchStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SwitchStatementSyntax)base.VisitSwitchStatement(current)!
        );

    /// <summary>
    /// Places the section's labels and statements before visiting their interiors, then reconciles after child
    /// changes such as a statement becoming multiline.
    /// </summary>
    /// <example>With default options at section level 3:
    /// <code>
    /// // Before:
    ///             case 1: M(); break;
    /// // After:
    ///             case 1:
    ///                 M();
    ///                 break;
    /// </code></example>
    public override SyntaxNode VisitSwitchSection(SwitchSectionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SwitchSectionSyntax)base.VisitSwitchSection(current)!
        );

    /// <summary>
    /// Places the case value and colon before visiting the value, then reconciles after value changes such as
    /// the value becoming multiline.
    /// </summary>
    /// <example>With default options at label level 3:
    /// <code>
    /// // Before:
    ///             case 1
    ///             :
    /// // After:
    ///             case 1:
    /// </code></example>
    public override SyntaxNode VisitCaseSwitchLabel(CaseSwitchLabelSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CaseSwitchLabelSyntax)base.VisitCaseSwitchLabel(current)!
        );

    /// <summary>
    /// Places the pattern, when clause and colon before visiting them, then reconciles after child changes such
    /// as the when clause becoming multiline.
    /// </summary>
    /// <example>With default options at label level 3:
    /// <code>
    /// // Before:
    ///             case
    ///                 int x when x &gt; 0:
    /// // After:
    ///             case
    ///                 int x
    ///             when x &gt; 0:
    /// </code></example>
    public override SyntaxNode VisitCasePatternSwitchLabel(CasePatternSwitchLabelSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CasePatternSwitchLabelSyntax)base.VisitCasePatternSwitchLabel(current)!
        );

    /// <summary>
    /// Places the switch keyword, braces, arm starts and commas before visiting the governing expression and
    /// arms, then reconciles after child changes such as an arm becoming multiline.
    /// </summary>
    /// <example>With default options at expression level 2:
    /// <code>
    /// // Before:
    ///         x switch { 1 =&gt; "a", _ =&gt; "b" }
    /// // After:
    ///         x switch
    ///         {
    ///             1 =&gt; "a",
    ///             _ =&gt; "b"
    ///         }
    /// </code></example>
    public override SyntaxNode VisitSwitchExpression(SwitchExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SwitchExpressionSyntax)base.VisitSwitchExpression(current)!
        );

    /// <summary>
    /// Places the arm's when clause, arrow and result before visiting them, then reconciles after child changes
    /// such as the result becoming multiline.
    /// </summary>
    /// <example>With default options at arm level 3:
    /// <code>
    /// // Before:
    ///             &gt; 0
    ///             and &lt; 99 =&gt; "a"
    /// // After:
    ///             &gt; 0
    ///             and &lt; 99
    ///                 =&gt; "a"
    /// </code></example>
    public override SyntaxNode VisitSwitchExpressionArm(SwitchExpressionArmSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SwitchExpressionArmSyntax)base.VisitSwitchExpressionArm(current)!
        );

    /// <summary>
    /// Places the when clause's condition start before visiting it, then reconciles after condition changes
    /// such as the condition becoming multiline.
    /// </summary>
    /// <example>With default options at clause level 3:
    /// <code>
    /// // Before:
    ///             when a
    ///                 || b
    /// // After:
    ///             when
    ///                 a
    ///                 || b
    /// </code></example>
    public override SyntaxNode VisitWhenClause(WhenClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (WhenClauseSyntax)base.VisitWhenClause(current)!
        );

    /// <summary>Places the default label's colon; the label has no child nodes.</summary>
    /// <example>With default options at label level 3:
    /// <code>
    /// // Before:
    ///             default
    ///             :
    /// // After:
    ///             default:
    /// </code></example>
    public override SyntaxNode VisitDefaultSwitchLabel(DefaultSwitchLabelSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (DefaultSwitchLabelSyntax)base.VisitDefaultSwitchLabel(current)!
        );

    /// <summary>
    /// Places the else clause's statement before visiting it, keeping a nested if on the <c>else</c> line.
    /// </summary>
    /// <example>With default options at clause level 2:
    /// <code>
    /// // Before:
    ///         else
    ///             if (b) M();
    /// // After:
    ///         else if (b)
    ///             M();
    /// </code></example>
    public override SyntaxNode VisitElseClause(ElseClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ElseClauseSyntax)base.VisitElseClause(current)!
        );

    public override SyntaxNode VisitConstructorDeclaration(ConstructorDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(current)!
        );

    public override SyntaxNode VisitDestructorDeclaration(DestructorDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (DestructorDeclarationSyntax)base.VisitDestructorDeclaration(current)!
        );

    public override SyntaxNode VisitOperatorDeclaration(OperatorDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (OperatorDeclarationSyntax)base.VisitOperatorDeclaration(current)!
        );

    public override SyntaxNode VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ConversionOperatorDeclarationSyntax)base.VisitConversionOperatorDeclaration(current)!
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
    /// <summary>
    /// Places the dot and right part before visiting the left and right names, then reconciles after their own
    /// changes. Nested qualification formats through its own visit.
    /// </summary>
    /// <example>At field level 1:
    /// <code><![CDATA[
    /// // Before:
    ///     System
    ///         .Int32 value;
    /// // After:
    ///     System.Int32 value;
    /// ]]></code></example>
    public override SyntaxNode VisitQualifiedName(QualifiedNameSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (QualifiedNameSyntax)base.VisitQualifiedName(current)!
        );

    /// <summary>
    /// Places the <c>::</c> separator and name before visiting them, then reconciles after the name's own changes.
    /// </summary>
    /// <example>At field level 1:
    /// <code><![CDATA[
    /// // Before:
    ///     global
    ///         ::System.Int32 value;
    /// // After:
    ///     global::System.Int32 value;
    /// ]]></code></example>
    public override SyntaxNode VisitAliasQualifiedName(AliasQualifiedNameSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AliasQualifiedNameSyntax)base.VisitAliasQualifiedName(current)!
        );

    /// <summary>
    /// Places the type-argument opener against the identifier before visiting the list, then reconciles after the
    /// list's own changes. The list formats its entries, commas and closer.
    /// </summary>
    /// <example>At field level 1:
    /// <code><![CDATA[
    /// // Before:
    ///     System.Tuple
    ///         <int> value;
    /// // After:
    ///     System.Tuple<int> value;
    /// ]]></code></example>
    public override SyntaxNode VisitGenericName(GenericNameSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (GenericNameSyntax)base.VisitGenericName(current)!
        );

    /// <summary>
    /// Formats supplied type-argument entries and their closer before visiting entry types, so nested lists see
    /// their actual new context, then reconciles after entry changes.
    /// </summary>
    /// <example>At field level 1:
    /// <code><![CDATA[
    /// // Before:
    ///     System.Tuple<int,
    /// long> value;
    /// // After:
    ///     System.Tuple<
    ///         int,
    ///         long
    ///     > value;
    /// ]]></code></example>
    public override SyntaxNode VisitTypeArgumentList(TypeArgumentListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TypeArgumentListSyntax)base.VisitTypeArgumentList(current)!
        );

    public override SyntaxNode VisitTypeParameterList(TypeParameterListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TypeParameterListSyntax)base.VisitTypeParameterList(current)!
        );

    /// <summary>
    /// Applies entry-owned attribute-exterior and variance/identifier layout after the containing list places the
    /// entry, then reconciles after attribute-list children. Attribute-list interiors keep their own formatter.
    /// </summary>
    /// <example>At entry baseline 1 with default options:
    /// <code><![CDATA[
    /// // Before:
    /// interface I<
    ///     [A] out
    /// T
    /// > { }
    /// // After:
    /// interface I<
    ///     [A]
    ///     out
    ///         T
    /// > { }
    /// ]]></code></example>
    public override SyntaxNode VisitTypeParameter(TypeParameterSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TypeParameterSyntax)base.VisitTypeParameter(current)!
        );

    /// <summary>
    /// Applies parameter-owned part and attribute-exterior layout before ordinary child traversal and reconciles it
    /// afterward. The containing list establishes the entry start; type, default and attribute interiors stay with
    /// their owners.
    /// </summary>
    /// <example>With default options and list-established entry baseline 2:
    /// <code><![CDATA[
    /// // Before:
    ///     void M(
    ///         [In] ref
    ///     int value
    ///     ) { }
    /// // After:
    ///     void M(
    ///         [In]
    ///         ref
    ///             int value
    ///     ) { }
    /// ]]></code></example>
    public override SyntaxNode VisitParameter(ParameterSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ParameterSyntax)base.VisitParameter(current)!
        );

    public override SyntaxNode VisitParameterList(ParameterListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ParameterListSyntax)base.VisitParameterList(current)!
        );

    public override SyntaxNode VisitBracketedParameterList(BracketedParameterListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (BracketedParameterListSyntax)base.VisitBracketedParameterList(current)!
        );

    public override SyntaxNode VisitConstructorInitializer(ConstructorInitializerSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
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
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TypeParameterConstraintClauseSyntax)base.VisitTypeParameterConstraintClause(current)!
        );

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
            static current => current.NormalizeInlineSpacing(),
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
    ///         System.ICloneable,
    ///         System.IComparable
    /// { }
    /// </code></example>
    public override SyntaxNode VisitBaseList(BaseListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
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
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (PrimaryConstructorBaseTypeSyntax)base.VisitPrimaryConstructorBaseType(current)!
        );

    public override SyntaxNode VisitInterfaceDeclaration(InterfaceDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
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
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RecordDeclarationSyntax)base.VisitRecordDeclaration(current)!
        );

    public override SyntaxNode VisitArrowExpressionClause(ArrowExpressionClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ArrowExpressionClauseSyntax)base.VisitArrowExpressionClause(current)!
        );

    public override SyntaxNode VisitEqualsValueClause(EqualsValueClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (EqualsValueClauseSyntax)base.VisitEqualsValueClause(current)!
        );

    public override SyntaxNode VisitNameEquals(NameEqualsSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (NameEqualsSyntax)base.VisitNameEquals(current)!
        );

    public override SyntaxNode VisitAnonymousObjectMemberDeclarator(AnonymousObjectMemberDeclaratorSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AnonymousObjectMemberDeclaratorSyntax)base.VisitAnonymousObjectMemberDeclarator(current)!
        );

    public override SyntaxNode VisitVariableDeclaration(VariableDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (VariableDeclarationSyntax)base.VisitVariableDeclaration(current)!
        );

    public override SyntaxNode VisitVariableDeclarator(VariableDeclaratorSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (VariableDeclaratorSyntax)base.VisitVariableDeclarator(current)!
        );

    public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (MethodDeclarationSyntax)base.VisitMethodDeclaration(current)!
        );

    public override SyntaxNode VisitExplicitInterfaceSpecifier(ExplicitInterfaceSpecifierSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ExplicitInterfaceSpecifierSyntax)base.VisitExplicitInterfaceSpecifier(current)!
        );

    public override SyntaxNode VisitAccessorList(AccessorListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AccessorListSyntax)base.VisitAccessorList(current)!
        );

    public override SyntaxNode VisitAccessorDeclaration(AccessorDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AccessorDeclarationSyntax)base.VisitAccessorDeclaration(current)!
        );

    public override SyntaxNode VisitLocalFunctionStatement(LocalFunctionStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(current)!
        );

    public override SyntaxNode VisitExpressionStatement(ExpressionStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ExpressionStatementSyntax)base.VisitExpressionStatement(current)!
        );

    public override SyntaxNode VisitAssignmentExpression(AssignmentExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AssignmentExpressionSyntax)base.VisitAssignmentExpression(current)!
        );

    public override SyntaxNode VisitBinaryExpression(BinaryExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (BinaryExpressionSyntax)base.VisitBinaryExpression(current)!
        );

    /// <summary>
    /// Chops a conditional's <c>?</c> and <c>:</c> before visiting its condition and branches, then reconciles after
    /// child changes.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         return isA ? 1 : isB ? 2 : 0;
    /// // After:
    ///         return isA
    ///             ? 1
    ///             : isB
    ///                 ? 2
    ///                 : 0;
    /// </code></example>
    public override SyntaxNode VisitConditionalExpression(ConditionalExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ConditionalExpressionSyntax)base.VisitConditionalExpression(current)!
        );

    /// <summary>
    /// Aligns a multiline raw string's closer and content lines with its opener, once the host has placed it.
    /// The literal has no children; other literals are unchanged. No new line is passed: the alignment never
    /// inserts breaks, and the literal's own line endings are part of its value.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    ///         string value =
    ///             """
    ///                 text
    ///                 """;
    /// // After:
    ///         string value =
    ///             """
    ///             text
    ///             """;
    /// </code></example>
    public override SyntaxNode VisitLiteralExpression(LiteralExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current => current.ReformatLayout(_formattingOptions, _indentationWalker, _cancellationToken),
            current => (LiteralExpressionSyntax)base.VisitLiteralExpression(current)!
        );

    /// <summary>
    /// Aligns a multiline interpolated raw string's closer and text lines with its opener before visiting its
    /// interpolations, which take the string's baseline, then reconciles after child changes. No new line is
    /// passed: the alignment never inserts breaks, and the string's own line endings are part of its value.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    ///         string value =
    ///             $"""
    ///                 Name: {name}
    ///                 """;
    /// // After:
    ///         string value =
    ///             $"""
    ///             Name: {name}
    ///             """;
    /// </code></example>
    public override SyntaxNode VisitInterpolatedStringExpression(InterpolatedStringExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current => current.ReformatLayout(_formattingOptions, _indentationWalker, _cancellationToken),
            current => (InterpolatedStringExpressionSyntax)base.VisitInterpolatedStringExpression(current)!
        );

    /// <summary>Places a multiline interpolation's expression, alignment and closer before visiting them, then
    /// reconciles after child changes.</summary>
    /// <example><code>
    /// // Before:
    ///             $"Value {items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First()} end";
    /// // After:
    ///             $"Value {
    ///                 items.Where(x => x > 0)
    ///                     .Select(x => x * 2)
    ///                     .OrderBy(x => x)
    ///                     .First()
    ///             } end";
    /// </code></example>
    public override SyntaxNode VisitInterpolation(InterpolationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (InterpolationSyntax)base.VisitInterpolation(current)!
        );

    /// <summary>
    /// Places the expression start and <c>)</c> of multiline parentheses before visiting the expression, then
    /// reconciles after it becomes multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         return (isA || isB || isC || isD);
    /// // After:
    ///         return (
    ///             isA
    ///             || isB
    ///             || isC
    ///             || isD
    ///         );
    /// </code></example>
    public override SyntaxNode VisitParenthesizedExpression(ParenthesizedExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ParenthesizedExpressionSyntax)base.VisitParenthesizedExpression(current)!
        );

#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
    /// <summary>
    /// Joins or places keyword-operand parentheses before visiting their contents, then reconciles after the
    /// contents become multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         return unsafe (*a || *b || *c || *d);
    /// // After:
    ///         return unsafe (
    ///             *a
    ///             || *b
    ///             || *c
    ///             || *d
    ///         );
    /// </code></example>
    public override SyntaxNode VisitUnsafeExpression(UnsafeExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (UnsafeExpressionSyntax)base.VisitUnsafeExpression(current)!
        );
#pragma warning restore RSEXPERIMENTAL006

    public override SyntaxNode VisitCheckedExpression(CheckedExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CheckedExpressionSyntax)base.VisitCheckedExpression(current)!
        );
    public override SyntaxNode VisitSizeOfExpression(SizeOfExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SizeOfExpressionSyntax)base.VisitSizeOfExpression(current)!
        );
    public override SyntaxNode VisitTypeOfExpression(TypeOfExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TypeOfExpressionSyntax)base.VisitTypeOfExpression(current)!
        );
    public override SyntaxNode VisitDefaultExpression(DefaultExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (DefaultExpressionSyntax)base.VisitDefaultExpression(current)!
        );
    public override SyntaxNode VisitMakeRefExpression(MakeRefExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (MakeRefExpressionSyntax)base.VisitMakeRefExpression(current)!
        );
    public override SyntaxNode VisitRefTypeExpression(RefTypeExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RefTypeExpressionSyntax)base.VisitRefTypeExpression(current)!
        );
    public override SyntaxNode VisitRefValueExpression(RefValueExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RefValueExpressionSyntax)base.VisitRefValueExpression(current)!
        );

    /// <summary>
    /// Joins or places the operand after <c>await</c> before visiting the operand, then reconciles after child
    /// changes.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         await
    ///             t;
    /// // After:
    ///         await t;
    /// </code></example>
    public override SyntaxNode VisitAwaitExpression(AwaitExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AwaitExpressionSyntax)base.VisitAwaitExpression(current)!
        );

    public override SyntaxNode VisitPrefixUnaryExpression(PrefixUnaryExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (PrefixUnaryExpressionSyntax)base.VisitPrefixUnaryExpression(current)!
        );

    public override SyntaxNode VisitPostfixUnaryExpression(PostfixUnaryExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (PostfixUnaryExpressionSyntax)base.VisitPostfixUnaryExpression(current)!
        );

    public override SyntaxNode VisitCastExpression(CastExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CastExpressionSyntax)base.VisitCastExpression(current)!
        );

    public override SyntaxNode VisitRefExpression(RefExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RefExpressionSyntax)base.VisitRefExpression(current)!
        );

    public override SyntaxNode VisitRangeExpression(RangeExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RangeExpressionSyntax)base.VisitRangeExpression(current)!
        );

    public override SyntaxNode VisitDeclarationExpression(DeclarationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (DeclarationExpressionSyntax)base.VisitDeclarationExpression(current)!
        );

    public override SyntaxNode VisitDeclarationPattern(DeclarationPatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (DeclarationPatternSyntax)base.VisitDeclarationPattern(current)!
        );

    public override SyntaxNode VisitVarPattern(VarPatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (VarPatternSyntax)base.VisitVarPattern(current)!
        );

    public override SyntaxNode VisitUnaryPattern(UnaryPatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (UnaryPatternSyntax)base.VisitUnaryPattern(current)!
        );

    public override SyntaxNode VisitRelationalPattern(RelationalPatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RelationalPatternSyntax)base.VisitRelationalPattern(current)!
        );

    public override SyntaxNode VisitSlicePattern(SlicePatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SlicePatternSyntax)base.VisitSlicePattern(current)!
        );

    public override SyntaxNode VisitThrowExpression(ThrowExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ThrowExpressionSyntax)base.VisitThrowExpression(current)!
        );

    public override SyntaxNode VisitNameColon(NameColonSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (NameColonSyntax)base.VisitNameColon(current)!
        );

    public override SyntaxNode VisitExpressionColon(ExpressionColonSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ExpressionColonSyntax)base.VisitExpressionColon(current)!
        );

    public override SyntaxNode VisitAttributeTargetSpecifier(AttributeTargetSpecifierSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AttributeTargetSpecifierSyntax)base.VisitAttributeTargetSpecifier(current)!
        );

    public override SyntaxNode VisitAttribute(AttributeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AttributeSyntax)base.VisitAttribute(current)!
        );

    public override SyntaxNode VisitAttributeArgumentList(AttributeArgumentListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AttributeArgumentListSyntax)base.VisitAttributeArgumentList(current)!
        );

    public override SyntaxNode VisitAttributeArgument(AttributeArgumentSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AttributeArgumentSyntax)base.VisitAttributeArgument(current)!
        );

    public override SyntaxNode VisitLabeledStatement(LabeledStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (LabeledStatementSyntax)base.VisitLabeledStatement(current)!
        );

    public override SyntaxNode VisitBreakStatement(BreakStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (BreakStatementSyntax)base.VisitBreakStatement(current)!
        );

    public override SyntaxNode VisitContinueStatement(ContinueStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ContinueStatementSyntax)base.VisitContinueStatement(current)!
        );

    public override SyntaxNode VisitGotoStatement(GotoStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (GotoStatementSyntax)base.VisitGotoStatement(current)!
        );

    // An alignment clause owns only its inline spacing; the interpolation places its value.
    public override SyntaxNode VisitInterpolationAlignmentClause(InterpolationAlignmentClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            static current => (current, false),
            current => (InterpolationAlignmentClauseSyntax)base.VisitInterpolationAlignmentClause(current)!
        );

    public override SyntaxNode VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ParenthesizedLambdaExpressionSyntax)base.VisitParenthesizedLambdaExpression(current)!
        );

    public override SyntaxNode VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SimpleLambdaExpressionSyntax)base.VisitSimpleLambdaExpression(current)!
        );

    public override SyntaxNode VisitAnonymousMethodExpression(AnonymousMethodExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AnonymousMethodExpressionSyntax)base.VisitAnonymousMethodExpression(current)!
        );

    public override SyntaxNode VisitInvocationExpression(InvocationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (InvocationExpressionSyntax)base.VisitInvocationExpression(current)!
        );

    /// <summary>
    /// Places this access's own chain hop before visiting the receiver, so inner hops and hop lists read the
    /// chain's settled outer layout; reconciles after child changes. The chain decision is shared: every hop owner
    /// reads it from the same chain, and analysis reports the outermost owner whose hop changes.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         var sorted =
    ///             items.FilterBy(value).OrderBy(value).ThenBy(value);
    /// // After:
    ///         var sorted =
    ///             items.FilterBy(value)
    ///                 .OrderBy(value)
    ///                 .ThenBy(value);
    /// </code></example>
    public override SyntaxNode VisitMemberAccessExpression(MemberAccessExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (MemberAccessExpressionSyntax)base.VisitMemberAccessExpression(current)!
        );

    /// <summary>
    /// Places the <c>?</c> of this conditional access (a <c>?.</c> hop or an attached <c>?[</c>) before visiting
    /// its receiver and bound part, then reconciles after child changes.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         var name =
    ///             items?.Next?.Next?.DisplayName;
    /// // After:
    ///         var name =
    ///             items?.Next
    ///                 ?.Next
    ///                 ?.DisplayName;
    /// </code></example>
    public override SyntaxNode VisitConditionalAccessExpression(ConditionalAccessExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ConditionalAccessExpressionSyntax)base.VisitConditionalAccessExpression(current)!
        );

    /// <summary>Formats a member binding's dot / name boundary around ordinary child traversal.</summary>
    /// <example><c>items?.</c> / <c>FilterBy(value)</c> joins to <c>items?.FilterBy(value)</c>.</example>
    public override SyntaxNode VisitMemberBindingExpression(MemberBindingExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (MemberBindingExpressionSyntax)base.VisitMemberBindingExpression(current)!
        );

    /// <summary>
    /// Attaches the bracket list to its receiver before visiting the receiver and list, then reconciles after
    /// child changes such as the receiver becoming multiline.
    /// </summary>
    /// <example><c>items</c> / <c>[value]</c> joins to <c>items[value]</c>.</example>
    public override SyntaxNode VisitElementAccessExpression(ElementAccessExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ElementAccessExpressionSyntax)base.VisitElementAccessExpression(current)!
        );

    /// <summary>
    /// Schedules bracket-list-owned layout around ordinary child traversal, with the argument-list profile.
    /// </summary>
    /// <example>With max_line_length = 34, <c>return grid[first, second];</c> chops to one entry per line.</example>
    public override SyntaxNode VisitBracketedArgumentList(BracketedArgumentListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (BracketedArgumentListSyntax)base.VisitBracketedArgumentList(current)!
        );

    public override SyntaxNode VisitArrayType(ArrayTypeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ArrayTypeSyntax)base.VisitArrayType(current)!
        );

    /// <summary>Joins or places the pointer's element type / <c>*</c> boundary before visiting the element type, then reconciles after its changes.</summary>
    public override SyntaxNode VisitPointerType(PointerTypeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (PointerTypeSyntax)base.VisitPointerType(current)!
        );

    /// <summary>Joins or places the constraint keyword / <c>?</c> boundary.</summary>
    public override SyntaxNode VisitClassOrStructConstraint(ClassOrStructConstraintSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ClassOrStructConstraintSyntax)base.VisitClassOrStructConstraint(current)!
        );

    /// <summary>Joins or places the constructor constraint <c>new</c> / <c>(</c> and empty <c>(</c> / <c>)</c> boundaries.</summary>
    public override SyntaxNode VisitConstructorConstraint(ConstructorConstraintSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ConstructorConstraintSyntax)base.VisitConstructorConstraint(current)!
        );

    /// <summary>Places the allows clause <c>allows</c> / first-constraint boundary before visiting the constraint, then reconciles after its changes.</summary>
    public override SyntaxNode VisitAllowsConstraintClause(AllowsConstraintClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AllowsConstraintClauseSyntax)base.VisitAllowsConstraintClause(current)!
        );

    /// <summary>Places the <c>ref</c> / <c>struct</c> boundary, moving <c>struct</c> while its line is overlong.</summary>
    public override SyntaxNode VisitRefStructConstraint(RefStructConstraintSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RefStructConstraintSyntax)base.VisitRefStructConstraint(current)!
        );

    /// <summary>Joins or places the nullable type's element type / <c>?</c> boundary before visiting the element type, then reconciles after its changes.</summary>
    public override SyntaxNode VisitNullableType(NullableTypeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (NullableTypeSyntax)base.VisitNullableType(current)!
        );

    /// <summary>Places tuple-type elements before visiting them, so nested types see their new context, then reconciles after element changes.</summary>
    public override SyntaxNode VisitTupleType(TupleTypeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TupleTypeSyntax)base.VisitTupleType(current)!
        );

    /// <summary>Formats the element's type / name boundary before visiting the type, then reconciles after type changes.</summary>
    public override SyntaxNode VisitTupleElement(TupleElementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TupleElementSyntax)base.VisitTupleElement(current)!
        );

    /// <summary>Joins or places the function pointer's prefix boundaries before visiting its convention and signature list.</summary>
    public override SyntaxNode VisitFunctionPointerType(FunctionPointerTypeSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FunctionPointerTypeSyntax)base.VisitFunctionPointerType(current)!
        );

    /// <summary>Joins or places the convention keyword / list boundary before visiting the list.</summary>
    public override SyntaxNode VisitFunctionPointerCallingConvention(FunctionPointerCallingConventionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FunctionPointerCallingConventionSyntax)base.VisitFunctionPointerCallingConvention(current)!
        );

    /// <summary>Places unmanaged calling conventions before visiting them.</summary>
    public override SyntaxNode VisitFunctionPointerUnmanagedCallingConventionList(FunctionPointerUnmanagedCallingConventionListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FunctionPointerUnmanagedCallingConventionListSyntax)base.VisitFunctionPointerUnmanagedCallingConventionList(current)!
        );

    /// <summary>Places signature entries before visiting them, so nested types see their new context, then reconciles after entry changes.</summary>
    public override SyntaxNode VisitFunctionPointerParameterList(FunctionPointerParameterListSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FunctionPointerParameterListSyntax)base.VisitFunctionPointerParameterList(current)!
        );

    /// <summary>Formats the entry's modifier / type boundaries before visiting the type, then reconciles after type changes.</summary>
    public override SyntaxNode VisitFunctionPointerParameter(FunctionPointerParameterSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FunctionPointerParameterSyntax)base.VisitFunctionPointerParameter(current)!
        );

    public override SyntaxNode VisitArrayRankSpecifier(ArrayRankSpecifierSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.Reformat(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ArrayRankSpecifierSyntax)base.VisitArrayRankSpecifier(current)!
        );

    public override SyntaxNode VisitObjectCreationExpression(ObjectCreationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ObjectCreationExpressionSyntax)base.VisitObjectCreationExpression(current)!
        );

    public override SyntaxNode VisitImplicitObjectCreationExpression(ImplicitObjectCreationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ImplicitObjectCreationExpressionSyntax)base.VisitImplicitObjectCreationExpression(current)!
        );

    public override SyntaxNode VisitAnonymousObjectCreationExpression(AnonymousObjectCreationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (AnonymousObjectCreationExpressionSyntax)base.VisitAnonymousObjectCreationExpression(current)!
        );

    public override SyntaxNode VisitArrayCreationExpression(ArrayCreationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ArrayCreationExpressionSyntax)base.VisitArrayCreationExpression(current)!
        );

    public override SyntaxNode VisitImplicitArrayCreationExpression(ImplicitArrayCreationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ImplicitArrayCreationExpressionSyntax)base.VisitImplicitArrayCreationExpression(current)!
        );

    public override SyntaxNode VisitStackAllocArrayCreationExpression(StackAllocArrayCreationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (StackAllocArrayCreationExpressionSyntax)base.VisitStackAllocArrayCreationExpression(current)!
        );

    public override SyntaxNode VisitImplicitStackAllocArrayCreationExpression(ImplicitStackAllocArrayCreationExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ImplicitStackAllocArrayCreationExpressionSyntax)base.VisitImplicitStackAllocArrayCreationExpression(current)!
        );

    public override SyntaxNode VisitWithExpression(WithExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (WithExpressionSyntax)base.VisitWithExpression(current)!
        );

    public override SyntaxNode VisitInitializerExpression(InitializerExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (InitializerExpressionSyntax)base.VisitInitializerExpression(current)!
        );

    public override SyntaxNode VisitCollectionExpression(CollectionExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (CollectionExpressionSyntax)base.VisitCollectionExpression(current)!
        );

    public override SyntaxNode VisitTupleExpression(TupleExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (TupleExpressionSyntax)base.VisitTupleExpression(current)!
        );

    public override SyntaxNode VisitParenthesizedVariableDesignation(ParenthesizedVariableDesignationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ParenthesizedVariableDesignationSyntax)base.VisitParenthesizedVariableDesignation(current)!
        );

    /// <summary>
    /// Joins or moves <c>is</c> with its pattern before visiting the expression and pattern, then reconciles after
    /// the pattern becomes multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         return value is &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200;
    /// // After:
    ///         return value
    ///             is &gt; 0
    ///             and &lt; 10
    ///             or &gt; 100
    ///             and &lt; 200;
    /// </code></example>
    public override SyntaxNode VisitIsPatternExpression(IsPatternExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (IsPatternExpressionSyntax)base.VisitIsPatternExpression(current)!
        );

    /// <summary>
    /// Joins the type and clauses of a recursive pattern and places its designation before visiting the clauses.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// Point
    /// { X: 1 }
    /// // After:
    /// Point { X: 1 }
    /// </code></example>
    public override SyntaxNode VisitRecursivePattern(RecursivePatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (RecursivePatternSyntax)base.VisitRecursivePattern(current)!
        );

    /// <summary>
    /// Chops or expands a property pattern clause before visiting its subpatterns, then reconciles after a
    /// subpattern becomes multiline.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// Point { X: 1000000000000000000, Y: -2000000000000000000 }
    /// // After:
    /// Point {
    ///     X: 1000000000000000000,
    ///     Y: -2000000000000000000
    /// }
    /// </code></example>
    public override SyntaxNode VisitPropertyPatternClause(PropertyPatternClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (PropertyPatternClauseSyntax)base.VisitPropertyPatternClause(current)!
        );

    /// <summary>
    /// Chops or expands a positional pattern clause before visiting its subpatterns, then reconciles after a
    /// subpattern becomes multiline.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// Point(X: 1,
    ///     Y: 2)
    /// // After:
    /// Point(
    ///     X: 1,
    ///     Y: 2
    /// )
    /// </code></example>
    public override SyntaxNode VisitPositionalPatternClause(PositionalPatternClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (PositionalPatternClauseSyntax)base.VisitPositionalPatternClause(current)!
        );

    /// <summary>
    /// Chops or expands a list pattern and places its designation before visiting its entries, then reconciles
    /// after an entry becomes multiline.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// [1000000000, 2000000000, 300000000, 400000000, 500]
    /// // After:
    /// [
    ///     1000000000,
    ///     2000000000,
    ///     300000000,
    ///     400000000,
    ///     500
    /// ]
    /// </code></example>
    public override SyntaxNode VisitListPattern(ListPatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ListPatternSyntax)base.VisitListPattern(current)!
        );

    /// <summary>
    /// Joins a subpattern's pattern to its <c>Name:</c> before visiting the pattern.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// Inner:
    ///     { A: 2 }
    /// // After:
    /// Inner: { A: 2 }
    /// </code></example>
    public override SyntaxNode VisitSubpattern(SubpatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SubpatternSyntax)base.VisitSubpattern(current)!
        );

    /// <summary>
    /// Chops a binary pattern's own operator boundaries before visiting its operands, then reconciles after child
    /// changes.
    /// </summary>
    /// <example>At arm level 3:
    /// <code>
    /// // Before:
    ///             &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200
    /// // After:
    ///             &gt; 0
    ///             and &lt; 10
    ///             or &gt; 100
    ///             and &lt; 200
    /// </code></example>
    public override SyntaxNode VisitBinaryPattern(BinaryPatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (BinaryPatternSyntax)base.VisitBinaryPattern(current)!
        );

    /// <summary>
    /// Places the pattern start and <c>)</c> of multiline pattern parentheses before visiting the pattern, then
    /// reconciles after it becomes multiline.
    /// </summary>
    /// <example>At arm level 3:
    /// <code>
    /// // Before:
    ///             not (&gt; 0 and &lt; 10 and not 3 and not 7)
    /// // After:
    ///             not (
    ///                 &gt; 0
    ///                 and &lt; 10
    ///                 and not 3
    ///                 and not 7
    ///             )
    /// </code></example>
    public override SyntaxNode VisitParenthesizedPattern(ParenthesizedPatternSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ParenthesizedPatternSyntax)base.VisitParenthesizedPattern(current)!
        );

    public override SyntaxNode VisitSpreadElement(SpreadElementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SpreadElementSyntax)base.VisitSpreadElement(current)!
        );

#if ROSLYN_5_12_OR_GREATER
    public override SyntaxNode VisitWithElement(WithElementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (WithElementSyntax)base.VisitWithElement(current)!
        );
#endif

    public override SyntaxNode VisitArgument(ArgumentSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ArgumentSyntax)base.VisitArgument(current)!
        );

    public override SyntaxNode VisitLocalDeclarationStatement(LocalDeclarationStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (LocalDeclarationStatementSyntax)base.VisitLocalDeclarationStatement(current)!
        );

    /// <summary>
    /// Places the return value start and terminator before visiting the value, then reconciles after child
    /// changes such as the value becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         return 1
    ///                 ;
    /// // After:
    ///         return 1;
    /// </code></example>
    public override SyntaxNode VisitReturnStatement(ReturnStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ReturnStatementSyntax)base.VisitReturnStatement(current)!
        );

    /// <summary>
    /// Places the thrown value start and terminator before visiting the value, then reconciles after child
    /// changes such as the value becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 3:
    /// <code>
    /// // Before:
    ///             throw
    ///                 ;
    /// // After:
    ///             throw;
    /// </code></example>
    public override SyntaxNode VisitThrowStatement(ThrowStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (ThrowStatementSyntax)base.VisitThrowStatement(current)!
        );

    /// <summary>
    /// Places the yield return or break keyword, value start and terminator before visiting the value, then
    /// reconciles after child changes such as the value becoming multiline.
    /// </summary>
    /// <example>With default options at statement level 2:
    /// <code>
    /// // Before:
    ///         yield
    ///   return 1;
    /// // After:
    ///         yield
    ///             return 1;
    /// </code></example>
    public override SyntaxNode VisitYieldStatement(YieldStatementSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (YieldStatementSyntax)base.VisitYieldStatement(current)!
        );

    public override SyntaxNode VisitPropertyDeclaration(PropertyDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (PropertyDeclarationSyntax)base.VisitPropertyDeclaration(current)!
        );

    public override SyntaxNode VisitIndexerDeclaration(IndexerDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (IndexerDeclarationSyntax)base.VisitIndexerDeclaration(current)!
        );

    public override SyntaxNode VisitEventDeclaration(EventDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (EventDeclarationSyntax)base.VisitEventDeclaration(current)!
        );

    public override SyntaxNode VisitDelegateDeclaration(DelegateDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (DelegateDeclarationSyntax)base.VisitDelegateDeclaration(current)!
        );

    public override SyntaxNode VisitStructDeclaration(StructDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (StructDeclarationSyntax)base.VisitStructDeclaration(current)!
        );

#if ROSLYN_5_12_OR_GREATER
    public override SyntaxNode VisitUnionDeclaration(UnionDeclarationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (UnionDeclarationSyntax)base.VisitUnionDeclaration(current)!
        );
#endif

    /// <summary>Chops a query body below its from clause before visiting its clauses, then reconciles after child changes.</summary>
    public override SyntaxNode VisitQueryExpression(QueryExpressionSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (QueryExpressionSyntax)base.VisitQueryExpression(current)!
        );

    /// <summary>Starts each later clause, select or group, and continuation on its own line before visiting them, then reconciles after child changes.</summary>
    public override SyntaxNode VisitQueryBody(QueryBodySyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (QueryBodySyntax)base.VisitQueryBody(current)!
        );

    /// <summary>Places the identifier and continued body of an into continuation before visiting the body, then reconciles after child changes.</summary>
    public override SyntaxNode VisitQueryContinuation(QueryContinuationSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (QueryContinuationSyntax)base.VisitQueryContinuation(current)!
        );

    /// <summary>Places a from clause's parts before visiting its source, then reconciles after child changes.</summary>
    public override SyntaxNode VisitFromClause(FromClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (FromClauseSyntax)base.VisitFromClause(current)!
        );

    /// <summary>Places a let clause's equals and value before visiting the value, then reconciles after child changes.</summary>
    public override SyntaxNode VisitLetClause(LetClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (LetClauseSyntax)base.VisitLetClause(current)!
        );

    /// <summary>Chops a join clause before visiting its expressions, then reconciles after child changes.</summary>
    public override SyntaxNode VisitJoinClause(JoinClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (JoinClauseSyntax)base.VisitJoinClause(current)!
        );

    /// <summary>Places a join into identifier.</summary>
    public override SyntaxNode VisitJoinIntoClause(JoinIntoClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (JoinIntoClauseSyntax)base.VisitJoinIntoClause(current)!
        );

    /// <summary>Places a where condition before visiting it, then reconciles after child changes.</summary>
    public override SyntaxNode VisitWhereClause(WhereClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (WhereClauseSyntax)base.VisitWhereClause(current)!
        );

    /// <summary>Chops orderby orderings before visiting them, then reconciles after child changes.</summary>
    public override SyntaxNode VisitOrderByClause(OrderByClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (OrderByClauseSyntax)base.VisitOrderByClause(current)!
        );

    /// <summary>Places an ordering direction keyword.</summary>
    public override SyntaxNode VisitOrdering(OrderingSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (OrderingSyntax)base.VisitOrdering(current)!
        );

    /// <summary>Places a select expression before visiting it, then reconciles after child changes.</summary>
    public override SyntaxNode VisitSelectClause(SelectClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (SelectClauseSyntax)base.VisitSelectClause(current)!
        );

    /// <summary>Places a group clause's by part and key before visiting them, then reconciles after child changes.</summary>
    public override SyntaxNode VisitGroupClause(GroupClauseSyntax node) =>
        VisitTwice(
            node,
            static current => current.NormalizeInlineSpacing(),
            current =>
                current.ReformatLayout(
                    _formattingOptions,
                    _indentationWalker,
                    _newLine,
                    _cancellationToken
                ),
            current => (GroupClauseSyntax)base.VisitGroupClause(current)!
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
        Func<TSyntaxNode, (TSyntaxNode NewNode, bool Changed)> normalizeSpacing,
        Func<TSyntaxNode, (TSyntaxNode NewNode, bool Changed)> format,
        Func<TSyntaxNode, TSyntaxNode> visitBase
    )
        where TSyntaxNode : SyntaxNode
    {
        // Inline spacing comes first, so the owner's layout sees its normalized gaps.
        (TSyntaxNode spaced, bool spacingChanged) = normalizeSpacing(node);

        if (spacingChanged)
        {
            ChangesApplied = true;

            if (DoAnalysisOnly)
            {
                return node;
            }

            _indentationWalker.UpdateKey(node, spaced);
        }

        (TSyntaxNode newNode, bool changed) = format(spaced);

        if (changed)
        {
            ChangesApplied = true;

            if (DoAnalysisOnly)
            {
                return node;
            }
        }

        _indentationWalker.UpdateKey(spaced, newNode);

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
}

using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Resolves structural indentation levels from syntax relationships and line-leading placement,
/// caching results by node reference or token location for a single rewrite operation.
/// </summary>
/// <remarks>
/// Use this when choosing indentation for a node or token's current layout. Results are indentation levels,
/// not whitespace widths; formatting options determine how each level is rendered.
/// When replacing a part without changing its indentation baseline, call <see cref="UpdateKey"/>
/// before resolving the replacement or its children so it retains its enclosing context.
/// </remarks>
internal sealed class StructuralHonestyIndentationWalker
{
    private readonly CancellationToken _cancellationToken;

    /// <summary>
    /// Keys are syntax parts (nodes or tokens), including detached replacements. Values hold each part's
    /// indentation and counterpart in the updated immediate parent. For roots, PartWithParent is the root itself.
    /// </summary>
    private readonly Dictionary<SyntaxNodeOrToken, State> _stateCache = new(SyntaxPartComparer.Instance);

    internal StructuralHonestyIndentationWalker(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
    }

    /// <summary>
    /// Associates a replacement with the original part's indentation level and an updated immediate-parent context.
    /// </summary>
    /// <remarks>
    /// Call after a rewrite that preserves the part's indentation baseline and before querying the
    /// replacement or its descendants. This preserves context when the replacement has no parent.
    /// The original cache entry is retained; descendant cache entries are not copied. The caller must
    /// transfer a child's context separately when its source lies outside the replacement subtree.
    /// Do not use this to carry indentation across a move to a different structural baseline.
    /// </remarks>
    internal void UpdateKey(SyntaxNodeOrToken oldPart, SyntaxNodeOrToken newPart)
    {
        // Not a pure function, it builds cache, so this action makes sense
        uint indentCount = GetIndentCount(oldPart);

        if (oldPart == newPart)
        {
            return;
        }

        SyntaxNodeOrToken partWithParent = ReplaceInContext(GetPartWithParent(oldPart), newPart);
        _stateCache[newPart] = new(indentCount, partWithParent);
    }

    /// <summary>Checks the contextual part's leading placement using the shared source-position predicate.</summary>
    /// <example><c>using System;</c> has a leading directive but an inline semicolon.</example>
    internal bool IsLeading(SyntaxNodeOrToken part) =>
        GetPartWithParent(part).IsLeading(_cancellationToken);

    /// <summary>Returns the cached part with its preserved parent, or the supplied syntax when uncached.</summary>
    /// <example>A rewritten using directive resolves to its current contents inside its preserved namespace.</example>
    private SyntaxNodeOrToken GetPartWithParent(SyntaxNodeOrToken part) =>
        _stateCache.TryGetValue(part, out State state)
            ? state.PartWithParent
            : part;

    /// <summary>
    /// Replaces one direct child in its immediate contextual parent and retrieves the attached counterpart.
    /// Nodes and tokens use the same child ordinal; parentless parts retain their own syntax.
    /// </summary>
    /// <example>
    /// Replacing a directive in <c>namespace N { using System; }</c> with <c>using System.Text;</c>
    /// returns that new directive with the updated namespace as its parent, without mutating either input.
    /// </example>
    private SyntaxNodeOrToken ReplaceInContext(SyntaxNodeOrToken oldContext, SyntaxNodeOrToken newPart)
    {
        if (oldContext.Parent is not { } parent)
        {
            return newPart;
        }

        if (oldContext.IsNode != newPart.IsNode || newPart.RawKind == 0)
        {
            throw new ArgumentException("Expected a node or token replacement of the same category.", nameof(newPart));
        }

        ChildSyntaxList children = parent.ChildNodesAndTokens();

        for (int index = 0; index < children.Count; index++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            if (children[index] != oldContext)
            {
                continue;
            }

            SyntaxNode updatedParent =
                oldContext.IsNode
                    ? parent.ReplaceNode(oldContext.AsNode()!, newPart.AsNode()!)
                    : parent.ReplaceToken(oldContext.AsToken(), newPart.AsToken());

            return updatedParent.ChildNodesAndTokens()[index];
        }

        throw new InvalidOperationException("The contextual part is not a direct child of its parent.");
    }

    /// <summary>
    /// Returns a node or token's structural indentation level, resolving source-and-offset
    /// relationships up to a cached part or the root and caching the resulting levels.
    /// </summary>
    /// <remarks>
    /// Use before formatting a part's indentation, once its line placement is established.
    /// The result depends on syntax relationships and which tokens are line-leading, not on the
    /// number of spaces or tabs currently present. Supply a part with its enclosing context intact,
    /// or preserve that context with <see cref="UpdateKey"/> when replacing an ancestor.
    /// An uncached parentless part or a default part starts at level zero.
    /// </remarks>
    /// <returns>The number of indentation levels to render using the formatting options.</returns>
    internal uint GetIndentCount(SyntaxNodeOrToken part)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (_stateCache.TryGetValue(part, out State state))
        {
            return state.IndentCount;
        }

        Stack<(SyntaxNodeOrToken Part, uint Offset, bool Continuation)> unresolvedPath = new();
        SyntaxNodeOrToken current = part;
        bool continuation = false;

        while (current.RawKind != 0 && (continuation || !_stateCache.TryGetValue(current, out state)))
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken source, uint offset, bool sourceContinuation) =
                GetIndentationRelation(current, continuation);

            unresolvedPath.Push((current, offset, continuation));
            current = source;
            continuation = sourceContinuation;
        }

        uint indent = current.RawKind == 0 ? 0u : state.IndentCount;

        while (unresolvedPath.Count > 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken resolved, uint offset, bool resolvedContinuation) = unresolvedPath.Pop();

            indent += offset;

            // Continuation is a relation to resolve, not the part's current indentation.
            // Only resolved part starts may populate the scalar cache.
            if (!resolvedContinuation)
            {
                _stateCache[resolved] = new(indent, GetPartWithParent(resolved));
            }
        }

        return indent;
    }

    /// <summary>
    /// Returns the indentation of standalone leading trivia without changing the code's baseline.
    /// </summary>
    internal uint GetLeadingTriviaIndentCount(SyntaxNodeOrToken part)
    {
        uint indentCount = GetIndentCount(part);

        // Leading comments stay inside these delimiters; the closing tokens retain their own baseline.
        return part.Kind() switch
        {
            SyntaxKind.CloseBraceToken or SyntaxKind.CloseParenToken => indentCount + 1,
            _ => indentCount
        };
    }

    /// <summary>
    /// Identifies the node or token whose expected level supplies this part's baseline and the
    /// whole-level offset to add. A default source denotes the root's zero baseline.
    /// Continuation relations pass through placement containers to the immediate parent;
    /// other constructs establish their continuation one level beyond their own current start.
    /// Attached argument lists inherit the preceding direct component's start, including a continued creation type.
    /// Argument-list closers return to that baseline and standalone commas use one additional level.
    /// Type-parameter entries and commas use one level beyond the list start even when inline;
    /// the closing angle bracket returns to the list baseline without observing entry interiors.
    /// Clause direct continuations use one flat level beyond where; inline clauses inherit the
    /// preceding direct header component's start, not a closing line inside that component.
    /// Attribute lists inherit the host start; entries and commas use B + 1, or B + 2 when
    /// the target starts below the opener. Closers return to B, never a preceding entry's level.
    /// A base list and its colon share a start. A leading list uses one level beyond the declaration name;
    /// an inline list inherits the preceding direct header component's start.
    /// Separated base entries and commas use one level beyond the declaration name;
    /// inline entries inherit their preceding colon or entry's structural start.
    /// A primary-base argument opener inherits the entry type's start when attached,
    /// or its ordinary continuation level when detached, never the type's last-token level.
    /// </summary>
    /// <example>
    /// In this level-2 statement, scoped, ref, readonly, and int all resolve to level 3:
    /// <code>
    /// for (
    ///     scoped
    ///     ref
    ///     readonly
    ///     int alias = ref value; false;) { }
    /// </code>
    /// </example>
    /// <example>
    /// In this level-1 member, the attached list and angle brackets resolve to level 2;
    /// T, U, and the comma resolve to level 3 regardless of their authored whitespace:
    /// <code>
    /// void
    ///     M&lt;T,
    ///         U
    ///     &gt;() { }
    /// </code>
    /// </example>
    /// <example>
    /// Here the creation type starts at level 2; its attached list and closer use level 2,
    /// and the separated argument uses level 3 despite the type's closing line:
    /// <code><![CDATA[
    /// class C
    /// {
    ///     object value = new
    ///         System.Tuple<
    /// int>(
    /// 1
    /// );
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// Here the clause starts at level 3 because the declaration name continues at level 2;
    /// its separated name, colon, constraints, and comma all use level 4 without accumulating breaks:
    /// <code><![CDATA[
    /// class C
    /// {
    ///     void
    ///         M<T>()
    ///             where
    ///                 T
    ///                 : class
    ///                 ,
    ///                 new() { }
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// In this level-1 member, the detached target uses level 2, attributes and commas use
    /// level 3, and the closer and first header token return to level 1:
    /// <code><![CDATA[
    /// class C
    /// {
    ///     [
    ///         return:
    ///             System.Diagnostics.CodeAnalysis.MaybeNull
    ///     ]
    ///     string M() => "";
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// Here the nested declaration starts at level 1 and its name at level 2; its leading colon,
    /// both entries and standalone comma resolve to level 3 without accumulating further breaks:
    /// <code><![CDATA[
    /// class Outer
    /// {
    ///     interface
    ///         I
    ///             : System.IDisposable
    ///             ,
    ///             System.ICloneable { }
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// Here the primary-parameter component starts at level 2, so its following inline colon
    /// and first base entry use level 2 even though the closing parenthesis is on another line:
    /// <code><![CDATA[
    /// class Outer
    /// {
    ///     class
    ///         C(
    /// int value
    /// ) : object
    ///     { }
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// In this level-0 declaration, the base entry type starts at level 1. Its attached argument
    /// opener and closer use level 1 despite the multiline type; the argument uses level 2.
    /// Separating the opener below a protective comment instead gives it level 2 and its argument level 3:
    /// <code><![CDATA[
    /// class B<T>(int value) { }
    /// class C(int value)
    ///     : B<
    /// int
    /// >(
    /// value
    /// )
    /// { }
    /// ]]></code>
    /// </example>
    private (SyntaxNodeOrToken Source, uint Offset, bool Continuation) GetIndentationRelation(
        SyntaxNodeOrToken part,
        bool continuation
    )
    {
        SyntaxNode? parent = part.Parent;

        if (continuation)
        {
            return (part.Kind(), parent) switch
            {
                (SyntaxKind.RefType or SyntaxKind.ScopedType or SyntaxKind.VariableDeclaration, not null)
                    => (parent, 0, true),
                _ => (part, 1, false)
            };
        }

        if (parent is null)
        {
            return (default(SyntaxNodeOrToken), 0, false);
        }

        // Resolve a shared beginning through the parent, never back through its own first token.
        if (GetFirstToken(part) == GetFirstHeaderToken(parent))
        {
            return (parent, 0, false);
        }

        bool isFirstCodeOnLine = IsFirstCodeOnLine(part);

        return (part.Kind(), parent) switch
        {
            (
                SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken or SyntaxKind.SemicolonToken,
                RecordDeclarationSyntax
            )
                => (parent, 0, false),

            (SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken or SyntaxKind.SemicolonToken, NamespaceDeclarationSyntax)
                => (parent, 0, false),

            (SyntaxKind.SemicolonToken, FileScopedNamespaceDeclarationSyntax)
                => (parent, 0, false),

            (_, BaseNamespaceDeclarationSyntax declaration) when part == declaration.Name
                => (parent, isFirstCodeOnLine ? 1u : 0u, false),

            (_, NamespaceDeclarationSyntax)
                => (parent, 1, false),

            (_, FileScopedNamespaceDeclarationSyntax)
                => (parent, 0, false),

            // Scoped does not stack another continuation onto an already-continued statement header.
            (SyntaxKind.RefType, ScopedTypeSyntax) when isFirstCodeOnLine
                => (parent, 0, true),

            (_, RefTypeSyntax)
                => isFirstCodeOnLine
                    ? (parent, 0u, true)
                    : (GetPrecedingDirectComponent(parent, part), 0u, false),

            // Direct statement starts have a structural level even before the block moves them.
            // In particular a nested block is a statement here, not a host's body at offset zero.
            // A cached replacement body is parentless but retains this relationship.
            (_, BlockSyntax)
                when part.IsNode && part.AsNode() is StatementSyntax
                => (parent, 1, false),

            (SyntaxKind.ParameterList or SyntaxKind.TypeParameterList or SyntaxKind.ArgumentList, _)
                when !isFirstCodeOnLine
                => (GetPrecedingDirectComponent(parent, part), 0, false),

            (
                SyntaxKind.BaseConstructorInitializer or SyntaxKind.ThisConstructorInitializer,
                ConstructorDeclarationSyntax
            )
                => isFirstCodeOnLine ? (parent, 1u, false) : (GetPrecedingDirectComponent(parent, part), 0u, false),

            (_, ConstructorInitializerSyntax initializer)
                => isFirstCodeOnLine
                && initializer.Parent is ConstructorDeclarationSyntax constructor
                    ? (constructor, 1u, false)
                    : (GetPrecedingDirectComponent(parent, part), 0u, false),

            (SyntaxKind.BaseList, BaseTypeDeclarationSyntax declaration)
                => isFirstCodeOnLine
                    ? (declaration.Identifier, 1u, false)
                    : (GetPrecedingDirectComponent(parent, part), 0u, false),

            (_, BaseListSyntax { Parent: BaseTypeDeclarationSyntax declaration })
                => isFirstCodeOnLine
                    ? (declaration.Identifier, 1u, false)
                    : (GetPrecedingDirectComponent(parent, part), 0u, false),

            (SyntaxKind.CloseParenToken, ArgumentListSyntax) => (parent, 0, false),

            (SyntaxKind.CommaToken, ArgumentListSyntax) => (parent, 1, false),

            (SyntaxKind.CloseParenToken, ParameterListSyntax) => (parent, 0, false),

            (SyntaxKind.CommaToken, ParameterListSyntax) => (parent, 1, false),

            (SyntaxKind.GreaterThanToken, TypeParameterListSyntax) => (parent, 0, false),

            (SyntaxKind.TypeParameter or SyntaxKind.CommaToken, TypeParameterListSyntax)
                => (parent, 1, false),

            (_, TypeParameterConstraintClauseSyntax) => (parent, 1, false),

            (SyntaxKind.CloseBracketToken, AttributeListSyntax) => (parent, 0, false),

            (SyntaxKind.AttributeTargetSpecifier, AttributeListSyntax)
                => (parent, isFirstCodeOnLine ? 1u : 0u, false),

            (SyntaxKind.Attribute or SyntaxKind.CommaToken, AttributeListSyntax list)
                => (
                    parent,
                    list.Target is not null
                    && !list.OpenBracketToken.Span.ConnectsOnTheSameLineWith(
                        list.Target.Identifier.Span,
                        list.SyntaxTree,
                        _cancellationToken
                    )
                        ? 2u
                        : 1u,
                    false
                ),

            (SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken, BlockSyntax) => (parent, 0, false),

            (SyntaxKind.SemicolonToken, MethodDeclarationSyntax or ConstructorDeclarationSyntax) => (parent, 0, false),

            (
                SyntaxKind.Block
                or SyntaxKind.AccessorList
                or SyntaxKind.AttributeList
                or SyntaxKind.FileScopedNamespaceDeclaration
                or SyntaxKind.GlobalStatement,
                _
            )
                => (parent, 0, false),

            (SyntaxKind.TypeParameterConstraintClause, _)
                => isFirstCodeOnLine
                    ? (GetDeclarationNameComponent(parent), 1u, false)
                    : (GetPrecedingDirectComponent(parent, part), 0u, false),

            (
                not SyntaxKind.ArrowExpressionClause,
                MethodDeclarationSyntax
                or LocalFunctionStatementSyntax
                or DelegateDeclarationSyntax
                or ConstructorDeclarationSyntax
                or DestructorDeclarationSyntax
                or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax
            )
            or (SyntaxKind.IdentifierToken, BaseTypeDeclarationSyntax)
                => (
                    Source: parent,
                    Offset:
                        GetFirstHeaderToken(parent)
                            .Span
                            .ConnectsOnTheSameLineWith(
                                GetFirstToken(part).Span,
                                parent.SyntaxTree,
                                _cancellationToken
                            )
                                ? 0u
                                : 1u,
                    Continuation: false
                ),

            _ when !isFirstCodeOnLine
                => (parent, 0, false),

            (
                _,
                CompilationUnitSyntax
                or FileScopedNamespaceDeclarationSyntax
                or GlobalStatementSyntax
            )
                => (parent, 0, false),

            _ => (parent, 1, false)
        };
    }

    private SyntaxNodeOrToken GetPrecedingDirectComponent(SyntaxNode parent, SyntaxNodeOrToken part)
    {
        SyntaxNodeOrToken preceding = parent;

        // Attachment inherits a sibling's resolved start, never a closing line inside its interior.
        foreach (SyntaxNodeOrToken component in parent.ChildNodesAndTokens())
        {
            _cancellationToken.ThrowIfCancellationRequested();

            if (component == part)
            {
                break;
            }

            preceding = component;
        }

        return preceding;
    }

    private static SyntaxNodeOrToken GetDeclarationNameComponent(SyntaxNode declaration)
        => declaration switch
        {
            // Constraints use the combined name's start; a parameter list uses its actual sibling.
            MethodDeclarationSyntax method =>
                method.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? method.Identifier,
            LocalFunctionStatementSyntax function => function.Identifier,
            TypeDeclarationSyntax type when type.Identifier.RawKind != 0 => type.Identifier,
            DelegateDeclarationSyntax @delegate => @delegate.Identifier,
            _ => declaration
        };

    /// <summary>
    /// Finds the first non-attribute token of an attributed host so its header shares the host's
    /// structural start, independently of breaks inside preceding attribute lists.
    /// Other nodes retain their ordinary first-token relationship; no syntax is changed.
    /// </summary>
    /// <example>
    /// For a parameter written as below, returns ref rather than the attribute opener:
    /// <code><![CDATA[
    /// [System.Runtime.InteropServices.In]
    /// ref int value
    /// ]]></code>
    /// For an unattributed parameter, int value returns int. A compilation unit containing only
    /// assembly attributes returns its EOF token, without imposing any EOF trivia requirements.
    /// </example>
    private static SyntaxToken GetFirstHeaderToken(SyntaxNode node)
    {
        SyntaxList<AttributeListSyntax> attributes = node.GetAttributeLists();

        return attributes.Count == 0
            ? node.GetFirstToken()
            : attributes[attributes.Count - 1].GetLastToken().GetNextToken();
    }

    private static SyntaxToken GetFirstToken(SyntaxNodeOrToken part)
        => part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();

    /// <summary>Reports code-line placement independently of indentation columns and comment prefixes.</summary>
    /// <example>
    /// <code>
    /// class C : object { } // false for the colon
    /// class D
    ///     : object { }     // true for the colon
    /// </code></example>
    private bool IsFirstCodeOnLine(SyntaxNodeOrToken part)
    {
        SyntaxToken first = GetFirstToken(part);
        SyntaxToken previous = first.GetPreviousToken();

        return previous.RawKind == 0
            || !previous.Span.ConnectsOnTheSameLineWith(first.Span, part.Parent!.SyntaxTree, _cancellationToken);
    }

    private readonly record struct State(uint IndentCount, SyntaxNodeOrToken PartWithParent);

    private sealed class SyntaxPartComparer : IEqualityComparer<SyntaxNodeOrToken>
    {
        internal static SyntaxPartComparer Instance { get; } = new();

        private SyntaxPartComparer()
        {
        }

        public bool Equals(SyntaxNodeOrToken x, SyntaxNodeOrToken y)
            => x.IsNode && y.IsNode
                ? ReferenceEquals(x.AsNode(), y.AsNode())
                : x == y;

        public int GetHashCode(SyntaxNodeOrToken obj)
            => obj.IsNode
                ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj.AsNode())
                : obj.AsToken().GetHashCode();
    }
}

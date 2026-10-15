using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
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

    private readonly Dictionary<SyntaxNodeOrToken, uint> _stateCache = new(SyntaxPartComparer.Instance);
    private readonly Dictionary<SyntaxNodeOrToken, ImmutableArray<int>> _changeCache = new(SyntaxPartComparer.Instance);
    private readonly FormattingChangeCollector? _changes;

    internal StructuralHonestyIndentationWalker(CancellationToken cancellationToken, FormattingChangeCollector? changes = null)
    {
        _cancellationToken = cancellationToken;
        _changes = changes;
    }

    /// <summary>
    /// Associates a replacement node or token with the original part's indentation level,
    /// resolving the original level first if it is not already cached.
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
        _stateCache[newPart] = GetIndentCount(oldPart);
        if (_changes is not null)
        {
            _changeCache[newPart] = GetChangeCauses(oldPart);
        }
    }

    /// <summary>
    /// Follows the same structural sources as indentation resolution, retaining placement events on that path.
    /// For example, moving an arrow's expression changes an attached list's baseline through its invocation;
    /// an unrelated edit in a sibling body is not on that path and supplies no cause.
    /// </summary>
    internal ImmutableArray<int> GetChangeCauses(SyntaxNodeOrToken part)
    {
        if (_changes is null)
        {
            return [];
        }

        if (_changeCache.TryGetValue(part, out ImmutableArray<int> cached))
        {
            return cached;
        }

        ImmutableArray<int>.Builder causes = ImmutableArray.CreateBuilder<int>();
        SyntaxNodeOrToken current = part;
        bool continuation = false;
        while (current.RawKind != 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (!continuation && _changeCache.TryGetValue(current, out cached))
            {
                causes.AddRange(cached);
                break;
            }

            causes.AddRange(_changes.PlacementCauses(current));
            (SyntaxNodeOrToken source, _, bool sourceContinuation) = GetIndentationRelation(current, continuation);
            current = source;
            continuation = sourceContinuation;
        }

        ImmutableArray<int> result = causes.Distinct().ToImmutableArray();
        _changeCache[part] = result;
        return result;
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

        if (_stateCache.TryGetValue(part, out uint indent))
        {
            return indent;
        }

        Stack<(SyntaxNodeOrToken Part, uint Offset, bool Continuation)> unresolvedPath = new();
        SyntaxNodeOrToken current = part;
        bool continuation = false;

        while (current.RawKind != 0 && (continuation || !_stateCache.TryGetValue(current, out indent)))
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken source, uint offset, bool sourceContinuation) =
                GetIndentationRelation(current, continuation);

            unresolvedPath.Push((current, offset, continuation));
            current = source;
            continuation = sourceContinuation;
        }

        while (unresolvedPath.Count > 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken resolved, uint offset, bool resolvedContinuation) = unresolvedPath.Pop();

            indent += offset;
            // Continuation is a relation to resolve, not the part's current indentation.
            // Only resolved part starts may populate the scalar cache.
            if (!resolvedContinuation)
            {
                _stateCache[resolved] = indent;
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
                => isFirstCodeOnLine && initializer.Parent is ConstructorDeclarationSyntax constructor
                    ? (constructor, 1u, false)
                    : (GetPrecedingDirectComponent(parent, part), 0u, false),

            (SyntaxKind.CloseParenToken, ArgumentListSyntax) => (parent, 0, false),

            (SyntaxKind.CommaToken, ArgumentListSyntax) => (parent, 1, false),

            (SyntaxKind.CloseParenToken, ParameterListSyntax) => (parent, 0, false),

            (SyntaxKind.CommaToken, ParameterListSyntax) => (parent, 1, false),

            (SyntaxKind.GreaterThanToken, TypeParameterListSyntax) => (parent, 0, false),

            (SyntaxKind.TypeParameter or SyntaxKind.CommaToken, TypeParameterListSyntax)
                => (parent, 1, false),

            (_, TypeParameterConstraintClauseSyntax) => (parent, 1, false),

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
            or (SyntaxKind.IdentifierToken, TypeDeclarationSyntax)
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

    private static SyntaxToken GetFirstHeaderToken(SyntaxNode node)
    {
        SyntaxList<AttributeListSyntax> attributes =
            node switch
            {
                MemberDeclarationSyntax member => member.AttributeLists,
                LocalFunctionStatementSyntax function => function.AttributeLists,
                AccessorDeclarationSyntax accessor => accessor.AttributeLists,
                _ => default
            };

        return attributes.Count == 0
            ? node.GetFirstToken()
            : attributes[attributes.Count - 1].GetLastToken().GetNextToken();
    }

    private static SyntaxToken GetFirstToken(SyntaxNodeOrToken part)
        => part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();

    private bool IsFirstCodeOnLine(SyntaxNodeOrToken part)
    {
        SyntaxToken first = GetFirstToken(part);
        SyntaxToken previous = first.GetPreviousToken();

        return previous.RawKind == 0
            || !previous.Span.ConnectsOnTheSameLineWith(first.Span, part.Parent!.SyntaxTree, _cancellationToken);
    }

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

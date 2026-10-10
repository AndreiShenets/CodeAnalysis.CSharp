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

    private readonly Dictionary<SyntaxNodeOrToken, uint> _stateCache = new(SyntaxPartComparer.Instance);
    private readonly Dictionary<RefTypeSyntax, uint> _refTypeContinuationCache = [];

    internal StructuralHonestyIndentationWalker(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
    }

    /// <summary>
    /// Associates a replacement node or token with the original part's indentation level,
    /// resolving the original level first if it is not already cached.
    /// </summary>
    /// <remarks>
    /// Call after a rewrite that preserves the part's indentation baseline and before querying the
    /// replacement or its descendants. This preserves context when the replacement has no parent.
    /// The original cache entry is retained; descendant cache entries are not copied.
    /// Ref-type replacements also retain the host continuation level, which can equal their start level.
    /// Do not use this to carry indentation across a move to a different structural baseline.
    /// </remarks>
    internal void UpdateKey(SyntaxNodeOrToken oldPart, SyntaxNodeOrToken newPart)
    {
        _stateCache[newPart] = GetIndentCount(oldPart);

        if (oldPart.AsNode() is RefTypeSyntax oldRefType && newPart.AsNode() is RefTypeSyntax newRefType)
        {
            // A detached ref-type replacement must retain both its start and its host continuation context.
            _refTypeContinuationCache[newRefType] = GetRefTypeContinuationIndentCount(oldRefType);
        }
    }

    /// <summary>
    /// Returns one continuation level beyond the structural host, ignoring authored indentation and scoped wrappers.
    /// A ref type already on that continuation does not introduce another level for its internal parts.
    /// </summary>
    /// <example>
    /// In each method below the result is 2; the ref type's own start level may be 1 or 2:
    /// <code>
    /// class C
    /// {
    ///     ref readonly int M() { throw new System.Exception(); }
    ///     public
    ///         ref readonly int N() { throw new System.Exception(); }
    /// }
    /// </code>
    /// </example>
    internal uint GetRefTypeContinuationIndentCount(RefTypeSyntax node)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (_refTypeContinuationCache.TryGetValue(node, out uint indent))
        {
            return indent;
        }

        (SyntaxNodeOrToken source, uint offset) = GetRefTypeContinuationRelation(node);
        indent = GetIndentCount(source) + offset;
        _refTypeContinuationCache[node] = indent;
        return indent;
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

        Stack<(SyntaxNodeOrToken Part, uint Offset)> unresolvedPath = new();
        SyntaxNodeOrToken current = part;

        while (current.RawKind != 0 && !_stateCache.TryGetValue(current, out indent))
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken source, uint offset) = GetIndentationRelation(current);

            unresolvedPath.Push((current, offset));
            current = source;
        }

        while (unresolvedPath.Count > 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken resolved, uint offset) = unresolvedPath.Pop();

            indent += offset;
            _stateCache[resolved] = indent;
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
    private (SyntaxNodeOrToken Source, uint Offset) GetIndentationRelation(SyntaxNodeOrToken part)
    {
        SyntaxNode? parent = part.Parent;

        if (parent is null)
        {
            return (default(SyntaxNodeOrToken), 0);
        }

        // Resolve a shared beginning through the parent, never back through its own first token.
        if (GetFirstToken(part) == GetFirstHeaderToken(parent))
        {
            return (parent, 0);
        }

        bool isFirstCodeOnLine = IsFirstCodeOnLine(part);

        return (part.Kind(), parent) switch
        {
            // Scoped does not stack another continuation onto an already-continued statement header.
            (SyntaxKind.RefType, ScopedTypeSyntax) when isFirstCodeOnLine
                => GetRefTypeContinuationRelation((RefTypeSyntax)part.AsNode()!),

            (_, RefTypeSyntax refType)
                => isFirstCodeOnLine
                    ? GetRefTypeContinuationRelation(refType)
                    : (GetPrecedingDirectComponent(parent, part), 0),

            // Direct statement starts have a structural level even before the block moves them.
            // In particular a nested block is a statement here, not a host's body at offset zero.
            // A cached replacement body is parentless but retains this relationship.
            (_, BlockSyntax)
                when part.IsNode && part.AsNode() is StatementSyntax
                => (parent, 1),

            (SyntaxKind.ParameterList or SyntaxKind.TypeParameterList, _) when !isFirstCodeOnLine
                => (GetPrecedingDirectComponent(parent, part), 0),

            (SyntaxKind.CloseParenToken, ParameterListSyntax) => (parent, 0),

            (SyntaxKind.CommaToken, ParameterListSyntax) => (parent, 1),

            (SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken, BlockSyntax) => (parent, 0),

            (SyntaxKind.SemicolonToken, MethodDeclarationSyntax) => (parent, 0),

            (
                SyntaxKind.Block
                or SyntaxKind.AccessorList
                or SyntaxKind.AttributeList
                or SyntaxKind.FileScopedNamespaceDeclaration
                or SyntaxKind.GlobalStatement,
                _
            )
                => (parent, 0),

            (SyntaxKind.TypeParameterConstraintClause, _)
                => isFirstCodeOnLine
                    ? (GetDeclarationNameComponent(parent), 1u)
                    : (parent, 0u),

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
                                : 1u
                ),

            _ when !isFirstCodeOnLine
                => (parent, 0),

            (
                _,
                CompilationUnitSyntax
                or FileScopedNamespaceDeclarationSyntax
                or GlobalStatementSyntax
            )
                => (parent, 0),

            _ => (parent, 1)
        };
    }

    /// <summary>
    /// Relates internal ref-type continuations to their declaration, statement header, or lambda host.
    /// Scoped wrappers and variable-declaration containers add no continuation levels.
    /// A detached replacement's preserved start cannot exceed its host continuation level.
    /// </summary>
    /// <example>
    /// For the ref type in <c>foreach (ref readonly int item in values)</c>, the source is the foreach
    /// statement and the offset is 1, whether ref is inline or on an authored continuation line.
    /// </example>
    private (SyntaxNodeOrToken Source, uint Offset) GetRefTypeContinuationRelation(RefTypeSyntax node)
    {
        SyntaxNode? host = node.Parent;
        while (host is ScopedTypeSyntax)
        {
            host = host.Parent;
        }

        // For detached replacements, the cached start may already include the host's continuation.
        // The remaining offset is nonnegative; checked subtraction rejects inconsistent cached context.
        return host switch
        {
            VariableDeclarationSyntax declaration => (declaration.Parent ?? declaration, 1),
            null => (
                node,
                _refTypeContinuationCache.TryGetValue(node, out uint continuation)
                    ? checked(continuation - GetIndentCount(node))
                    : 1u
            ),
            _ => (host, 1)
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

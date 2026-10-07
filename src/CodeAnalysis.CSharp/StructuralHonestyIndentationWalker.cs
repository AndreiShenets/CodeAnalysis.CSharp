using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Resolves structural indentation levels from syntax relationships and line-leading placement,
/// caching results by node reference for a single rewrite operation.
/// </summary>
/// <remarks>
/// Use this when choosing indentation for a node's current layout. Results are indentation levels,
/// not whitespace widths; formatting options determine how each level is rendered.
/// When replacing a node without changing its indentation baseline, call <see cref="UpdateKey"/>
/// before resolving indentation in the replacement subtree so it retains its enclosing context.
/// </remarks>
internal sealed class StructuralHonestyIndentationWalker
{
    private readonly CancellationToken _cancellationToken;

    private readonly Dictionary<SyntaxNode, uint> _stateCache = new(ReferenceSyntaxNodeComparer.Instance);

    internal StructuralHonestyIndentationWalker(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
    }

    /// <summary>
    /// Associates a replacement node with the original node's indentation level,
    /// resolving the original level first if it is not already cached.
    /// </summary>
    /// <remarks>
    /// Call after a rewrite that preserves the node's indentation baseline and before querying the
    /// replacement or its descendants. This preserves context when the replacement has no parent.
    /// The original cache entry is retained; descendant cache entries are not copied.
    /// Do not use this to carry indentation across a move to a different structural baseline.
    /// </remarks>
    internal void UpdateKey(SyntaxNode oldNode, SyntaxNode newNode)
    {
        _stateCache[newNode] = GetIndentCount(oldNode);
    }

    /// <summary>
    /// Returns the node's structural indentation level, using its cached value or resolving and
    /// caching the syntax relationships up to a cached ancestor or the root.
    /// </summary>
    /// <remarks>
    /// Use before formatting a node's indentation, once its line placement is established.
    /// The result depends on syntax relationships and which tokens are line-leading, not on the
    /// number of spaces or tabs currently present. Supply a node with its enclosing context intact,
    /// or preserve that context with <see cref="UpdateKey"/> when replacing an ancestor.
    /// An uncached parentless node starts at level zero.
    /// </remarks>
    /// <returns>The number of indentation levels to render using the formatting options.</returns>
    internal uint GetIndentCount(SyntaxNode node)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (_stateCache.TryGetValue(node, out uint indent))
        {
            return indent;
        }

        Stack<(SyntaxNode Node, uint Offset)> unresolvedPath = new();
        SyntaxNode? current = node;

        while (current is not null && !_stateCache.TryGetValue(current, out indent))
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNode? source, uint offset) = GetIndentationRelation(current);

            unresolvedPath.Push((current, offset));
            current = source;
        }

        while (unresolvedPath.Count > 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNode resolved, uint offset) = unresolvedPath.Pop();

            indent += offset;
            _stateCache[resolved] = indent;
        }

        return indent;
    }

    private (SyntaxNode? Source, uint Offset) GetIndentationRelation(SyntaxNode node)
    {
        SyntaxNode? parent = node.Parent;

        if (parent is null)
        {
            return (null, 0);
        }

        if (node is ParameterListSyntax)
        {
            if (node.GetFirstToken() == GetFirstHeaderToken(parent))
            {
                return (parent, 0);
            }

            if (IsFirstCodeOnLine(node))
            {
                return (parent, 1);
            }

            // An attached opener shares the preceding direct component's start level.
            // Its opaque interior's closing-token line must not introduce another level.
            SyntaxToken precedingStart = GetFirstHeaderToken(parent);

            foreach (SyntaxNodeOrToken component in parent.ChildNodesAndTokens())
            {
                if (component.AsNode() == node)
                {
                    break;
                }

                precedingStart = component.IsNode ? component.AsNode()!.GetFirstToken() : component.AsToken();
            }

            return (parent, GetHeaderContinuation(parent, precedingStart));
        }

        if (!IsFirstCodeOnLine(node))
        {
            return (parent, 0);
        }

        // A declaration and its first header part share one beginning.
        if (node.GetFirstToken() == GetFirstHeaderToken(parent))
        {
            return (parent, 0);
        }

        return (node, parent) switch
        {
            (
                _,
                CompilationUnitSyntax
                or FileScopedNamespaceDeclarationSyntax
                or GlobalStatementSyntax
            )
                => (parent, 0),

            (
                BlockSyntax
                or AccessorListSyntax
                or AttributeListSyntax
                or FileScopedNamespaceDeclarationSyntax
                or GlobalStatementSyntax,
                _
            )
                => (parent, 0),

            (TypeParameterConstraintClauseSyntax, _)
                => (parent, 1 + GetDeclarationNameContinuation(parent)),

            _ => (parent, 1)
        };
    }

    private uint GetDeclarationNameContinuation(SyntaxNode declaration)
    {
        SyntaxToken name =
            declaration switch
            {
                MethodDeclarationSyntax method =>
                    method.ExplicitInterfaceSpecifier?.GetFirstToken()
                    ?? method.Identifier,
                LocalFunctionStatementSyntax function => function.Identifier,
                TypeDeclarationSyntax type => type.Identifier,
                DelegateDeclarationSyntax @delegate => @delegate.Identifier,
                _ => default
            };

        // Unnamed declarations retain their header baseline.
        if (name.RawKind == 0)
        {
            return 0;
        }

        return GetHeaderContinuation(declaration, name);
    }

    private uint GetHeaderContinuation(SyntaxNode declaration, SyntaxToken token)
    {
        return GetFirstHeaderToken(declaration).Span.ConnectsOnTheSameLineWith(token.Span, declaration.SyntaxTree, _cancellationToken)
            ? 0u
            : 1u;
    }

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

    private bool IsFirstCodeOnLine(SyntaxNode node)
    {
        SyntaxToken first = node.GetFirstToken();
        SyntaxToken previous = first.GetPreviousToken();

        return previous.RawKind == 0
            || !previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, _cancellationToken);
    }

    private sealed class ReferenceSyntaxNodeComparer : IEqualityComparer<SyntaxNode>
    {
        internal static ReferenceSyntaxNodeComparer Instance { get; } = new();

        private ReferenceSyntaxNodeComparer()
        {
        }

        public bool Equals(SyntaxNode x, SyntaxNode y) => ReferenceEquals(x, y);

        public int GetHashCode(SyntaxNode obj)
            => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}

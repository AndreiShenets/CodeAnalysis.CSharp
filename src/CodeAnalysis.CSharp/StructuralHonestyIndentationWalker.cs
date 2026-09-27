using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal sealed class StructuralHonestyIndentationWalker
{
    private readonly CancellationToken _cancellationToken;

    private readonly Dictionary<SyntaxNode, uint> _stateCache = new(ReferenceSyntaxNodeComparer.Instance);

    internal StructuralHonestyIndentationWalker(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
    }

    internal void UpdateKey(SyntaxNode oldNode, SyntaxNode newNode)
    {
        _stateCache[newNode] = GetIndentCount(oldNode);
    }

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

            // A separated expression uses its host without counting the arrow again.
            (ExpressionSyntax, ArrowExpressionClauseSyntax { Parent: { } host })
                => (host, 1),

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

        SyntaxToken first = GetFirstHeaderToken(declaration);

        return first.Span.ConnectsOnTheSameLineWith(name.Span, declaration.SyntaxTree, _cancellationToken)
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

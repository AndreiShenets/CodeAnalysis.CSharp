using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal sealed class StructuralHonestyIndentationWalker
{
    private readonly CancellationToken _cancellationToken;

    private readonly Dictionary<SyntaxNode, uint> _stateCache =
        new(ReferenceSyntaxNodeComparer.Instance);

    private SyntaxNode _currentRoot;

    internal StructuralHonestyIndentationWalker(SyntaxNode node, CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        _currentRoot = GetSyntaxRoot(node);
        SetRoot(_currentRoot);
    }

    internal uint GetIndentCount(SyntaxNode node)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        SyntaxNode requestedRoot = GetSyntaxRoot(node);
        if (!ReferenceEquals(requestedRoot, _currentRoot))
        {
            SetRoot(requestedRoot);
        }

        if (_stateCache.TryGetValue(node, out uint indent))
        {
            return indent;
        }

        Stack<SyntaxNode> unresolvedPath = new();
        SyntaxNode current = node;

        while (!_stateCache.TryGetValue(current, out indent))
        {
            _cancellationToken.ThrowIfCancellationRequested();

            unresolvedPath.Push(current);
            current = current.Parent ?? _currentRoot;
        }

        while (unresolvedPath.Count > 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            SyntaxNode child = unresolvedPath.Pop();

            indent += GetAdditionalIndent(child);
            _stateCache[child] = indent;
        }

        return indent;
    }

    private void SetRoot(SyntaxNode root)
    {
        _currentRoot = root;
        _stateCache.Clear();
        _stateCache[_currentRoot] = 0;
    }

    private SyntaxNode GetSyntaxRoot(SyntaxNode node) =>
        node.SyntaxTree.GetRoot(_cancellationToken);

    private uint GetAdditionalIndent(SyntaxNode child)
    {
        if (!child.IsLeading(_cancellationToken))
        {
            return 0;
        }

        if (child.Parent is FileScopedNamespaceDeclarationSyntax or GlobalStatementSyntax or CompilationUnitSyntax)
        {
            return 0;
        }

        return child switch
        {
            GlobalStatementSyntax
            or CompilationUnitSyntax
            or NamespaceDeclarationSyntax
            or FileScopedNamespaceDeclarationSyntax
            or BlockSyntax
                => 0,

            _ => 1,
        };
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

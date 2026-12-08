using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Structural baselines: indentation levels resolved from syntax relationships and line-leading placement in the
/// current layout, by walking <c>(Source, Offset)</c> relations up the connected tree. Only the layout-independent
/// shared-beginning hops are cached, so a long left-nested chain resolves in one step.
/// </summary>
internal sealed partial class FormatContext
{
    private readonly Dictionary<SyntaxNode, SyntaxNode> _sharedBeginningRoots = [];

    /// <summary>
    /// Returns a part's structural indentation level in the current layout: the sum of offsets along its chain of
    /// baseline sources up to the root.
    /// </summary>
    /// <example>In this level-1 member, <c>T</c>, <c>U</c> and the comma resolve to level 3 and the angle brackets
    /// to level 2, whatever their authored whitespace:
    /// <code>
    /// void
    ///     M&lt;T,
    ///         U
    ///     &gt;() { }
    /// </code></example>
    internal uint GetBaseline(SyntaxNodeOrToken part)
    {
        uint total = 0;
        SyntaxNodeOrToken current = part;

        while (current.RawKind != 0)
        {
            CancellationToken.ThrowIfCancellationRequested();

            if (current.AsNode() is { } node)
            {
                current = GetSharedBeginningRoot(node);
            }

            (SyntaxNodeOrToken source, uint offset) = GetRelation(current);

            total += offset;
            current = source;
        }

        return total;
    }

    /// <summary>
    /// Returns the outermost ancestor that <paramref name="node"/> reaches through shared-beginning relations: each
    /// starts with its parent's first header token, so it resolves from the parent at offset 0 in every layout.
    /// </summary>
    /// <example>In <c>a + b + c</c>, <c>a</c> and <c>a + b</c> return the whole expression.</example>
    private SyntaxNode GetSharedBeginningRoot(SyntaxNode node)
    {
        if (_sharedBeginningRoots.TryGetValue(node, out SyntaxNode? cached))
        {
            return cached;
        }

        List<SyntaxNode>? path = null;
        SyntaxNode current = node;

        while (true)
        {
            if (current.Parent is not { } parent
                || FirstToken(current) != GetFirstHeaderToken(parent)
            )
            {
                break;
            }

            (path ??= []).Add(current);
            current = parent;

            if (_sharedBeginningRoots.TryGetValue(current, out SyntaxNode? parentRoot))
            {
                current = parentRoot;

                break;
            }
        }

        if (path is not null)
        {
            foreach (SyntaxNode member in path)
            {
                _sharedBeginningRoots[member] = current;
            }
        }
        else
        {
            _sharedBeginningRoots[node] = current;
        }

        return current;
    }

    /// <summary>
    /// Returns the first non-attribute token of an attributed host, so its header shares the host's structural
    /// start independently of breaks inside preceding attribute lists.
    /// </summary>
    /// <example>For <c>[In]</c> / <c>ref int value</c>, returns <c>ref</c>.</example>
    internal SyntaxToken GetFirstHeaderToken(SyntaxNode node)
    {
        SyntaxList<AttributeListSyntax> attributes = node.GetAttributeLists();

        return attributes.Count == 0
            ? FirstToken(node)
            : attributes[attributes.Count - 1]
                .GetLastToken()
                .GetNextToken();
    }


    private (SyntaxNodeOrToken Source, uint Offset) GetRelation(SyntaxNodeOrToken part)
    {
        SyntaxNode? parent = part.Parent;

        if (parent is null)
        {
            return (default, 0);
        }

        // Resolve a shared beginning through the parent, never back through its own first token.
        // Nodes were already lifted past every shared beginning by GetSharedBeginningRoot.
        if (part.IsToken
            && FirstToken(part) == GetFirstHeaderToken(parent)
        )
        {
            return (parent, 0);
        }

        return FormatterRegistry.Get(parent.Kind()) is { } formatter
            ? formatter.GetChildBaseline(parent, part, this)
            : this.GetDefaultChildBaseline(parent, part);
    }
}

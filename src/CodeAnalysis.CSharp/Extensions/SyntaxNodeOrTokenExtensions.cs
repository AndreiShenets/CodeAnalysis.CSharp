using System.Linq;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxNodeOrTokenExtensions
{
    /// <summary>Reports whether a direct part is the given token.</summary>
    /// <example><c>left.Is(node.OpenParenToken)</c> is true for the list's own <c>(</c>.</example>
    internal static bool Is(this SyntaxNodeOrToken part, SyntaxToken token) =>
        part.IsToken && part.AsToken() == token;

    /// <summary>Reports whether a direct part is the given child node; a missing child matches nothing.</summary>
    /// <example><c>right.Is(node.ArgumentList)</c> is true for the creation's own argument list.</example>
    internal static bool Is(this SyntaxNodeOrToken part, SyntaxNode? child) =>
        child is not null && part.IsNode && part.AsNode() == child;

    /// <summary>Reports whether a direct part is one of the given tokens.</summary>
    /// <example><c>left.IsIn(node.Modifiers)</c> is true for <c>public</c> in <c>public static</c>.</example>
    internal static bool IsIn(this SyntaxNodeOrToken part, SyntaxTokenList tokens) =>
        part.IsToken && tokens.Contains(part.AsToken());

    /// <summary>Reports whether a direct part is an element of the given list.</summary>
    /// <example><c>right.IsIn(node.AttributeLists)</c> is true for <c>[B]</c> in <c>[A][B]</c>.</example>
    internal static bool IsIn<TChild>(this SyntaxNodeOrToken part, SyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsNode
        && part.AsNode() is TChild
        && list.Count > 0
        && part.Parent == list[0].Parent
        && list.FullSpan.Contains(part.FullSpan);

    /// <summary>Reports whether a direct part is an element of the given separated list.</summary>
    /// <example><c>right.IsIn(node.Parameters)</c> is true for <c>int second</c> in <c>(int first, int second)</c>.
    /// </example>
    internal static bool IsIn<TChild>(this SyntaxNodeOrToken part, SeparatedSyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsNode
        && part.AsNode() is TChild
        && list.Count > 0
        && part.Parent == list[0].Parent
        && list.FullSpan.Contains(part.FullSpan);

    /// <summary>Reports whether a direct part is a separator of the given separated list.</summary>
    /// <example><c>left.IsSeparatorOf(node.Parameters)</c> is true for the comma in <c>(int first, int second)</c>.
    /// </example>
    internal static bool IsSeparatorOf<TChild>(this SyntaxNodeOrToken part, SeparatedSyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsToken
        && list.SeparatorCount > 0
        && part.Parent == list[0].Parent
        && list.FullSpan.Contains(part.FullSpan);

    extension(SyntaxNode node)
    {
        internal SyntaxNodeOrToken AsSyntaxNodeOrToken() => node;
    }

    extension(SyntaxToken token)
    {
        internal SyntaxNodeOrToken AsSyntaxNodeOrToken() => token;
    }
}

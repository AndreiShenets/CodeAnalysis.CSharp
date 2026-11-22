using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>The separator an owner requires at an inline gap.</summary>
internal enum InlineSeparator
{
    None,
    Space
}

internal static class InlineSpacingExtensions
{
    /// <summary>
    /// Sets the gap between two adjacent tokens to the required separator when both share a line and the gap holds
    /// only whitespace. Otherwise returns both tokens unchanged. The separator moves into the left token's trailing
    /// trivia and the right token's leading trivia becomes empty.
    /// </summary>
    /// <example><code>
    /// // Space:
    /// int     x  →  int x
    /// a+b        →  a + b
    /// // None:
    /// M(   )     →  M()
    /// // Unchanged: the gap crosses a line or holds a comment
    /// a   /*keep*/  +b
    /// </code></example>
    internal static (SyntaxToken Left, SyntaxToken Right) WithInlineSpacing(
        this SyntaxToken left,
        SyntaxToken right,
        InlineSeparator separator
    )
    {
        if (!IsWhitespaceOnly(left.TrailingTrivia) || !IsWhitespaceOnly(right.LeadingTrivia))
        {
            return (left, right);
        }

        // A single one-character whitespace trivia can still be a tab; equivalence compares kind and text in place.
        bool alreadySet =
            right.LeadingTrivia.Count == 0
            && (
                separator == InlineSeparator.Space
                    ? left.TrailingTrivia.Count == 1 && left.TrailingTrivia[0].IsEquivalentTo(SyntaxFactory.Space)
                    : left.TrailingTrivia.Count == 0
            );

        if (alreadySet)
        {
            return (left, right);
        }

        SyntaxTriviaList trailing =
            separator == InlineSeparator.Space
                ? SyntaxFactory.TriviaList(SyntaxFactory.Space)
                : SyntaxFactory.TriviaList();

        return (left.WithTrailingTrivia(trailing), right.WithLeadingTrivia(SyntaxFactory.TriviaList()));
    }

    /// <summary>
    /// Applies inline spacing at every gap the node owns: the boundaries between its consecutive direct parts (child
    /// nodes and tokens), where the smallest node containing both neighboring tokens is this node. Zero-width parts are
    /// skipped, so their neighbors form the gap. The owner selects each separator from the two parts;
    /// <see langword="null"/> keeps the authored gap. Child interiors are unchanged.
    /// </summary>
    /// <example>For a parameter list owner returning None inside the parentheses and before commas, Space after
    /// commas:
    /// <code>
    /// // Before:
    /// ( int first ,  int second )
    /// // After (Changed = true):
    /// (int first, int second)
    /// </code></example>
    internal static (TNode Node, bool Changed) WithOwnedInlineSpacing<TNode>(
        this TNode node,
        Func<SyntaxNodeOrToken, SyntaxNodeOrToken, InlineSeparator?> separatorFor
    )
        where TNode : SyntaxNode
    {
        Dictionary<SyntaxToken, SyntaxToken> replacements = [];
        bool changed = false;
        SyntaxNodeOrToken? previous = null;

        foreach (SyntaxNodeOrToken child in node.ChildNodesAndTokens())
        {
            if (child.Span.IsEmpty)
            {
                continue;
            }

            if (previous is { } left && separatorFor(left, child) is { } separator)
            {
                SyntaxToken leftToken = left.LastToken();
                SyntaxToken rightToken = child.FirstToken();
                SyntaxToken currentLeft =
                    replacements.TryGetValue(leftToken, out SyntaxToken replacedLeft)
                        ? replacedLeft
                        : leftToken;

                SyntaxToken currentRight =
                    replacements.TryGetValue(rightToken, out SyntaxToken replacedRight)
                        ? replacedRight
                        : rightToken;


                (SyntaxToken newLeft, SyntaxToken newRight) =
                    currentLeft.WithInlineSpacing(currentRight, separator);

                if (newLeft != currentLeft || newRight != currentRight)
                {
                    replacements[leftToken] = newLeft;
                    replacements[rightToken] = newRight;
                    changed = true;
                }
            }

            previous = child;
        }

        return changed
            ? (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true)
            : (node, false);
    }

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
        part.IsNode && part.AsNode() is TChild child && list.Contains(child);

    /// <summary>Reports whether a direct part is an element of the given separated list.</summary>
    /// <example><c>right.IsIn(node.Parameters)</c> is true for <c>int second</c> in <c>(int first, int second)</c>.
    /// </example>
    internal static bool IsIn<TChild>(this SyntaxNodeOrToken part, SeparatedSyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsNode && part.AsNode() is TChild child && list.Contains(child);

    /// <summary>Reports whether a direct part is a separator of the given separated list.</summary>
    /// <example><c>left.IsSeparatorOf(node.Parameters)</c> is true for the comma in <c>(int first, int second)</c>.
    /// </example>
    internal static bool IsSeparatorOf<TChild>(this SyntaxNodeOrToken part, SeparatedSyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsToken && list.GetSeparators().Contains(part.AsToken());

    /// <summary>Returns a direct part's first token: the token itself, or a child node's first token.</summary>
    internal static SyntaxToken FirstToken(this SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : part.AsNode()!.GetFirstToken();

    /// <summary>Returns a direct part's last token: the token itself, or a child node's last token.</summary>
    /// <example>For the statement <c>{ }</c>, returns its <c>}</c>.</example>
    internal static SyntaxToken LastToken(this SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : part.AsNode()!.GetLastToken();

    private static bool IsWhitespaceOnly(SyntaxTriviaList trivia)
    {
        foreach (SyntaxTrivia item in trivia)
        {
            if (!item.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                return false;
            }
        }

        return true;
    }
}

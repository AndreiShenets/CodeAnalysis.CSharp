using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// The syntax-level view formatters use: line and width queries over the current layout, multiline predictions,
/// structural baselines, and gap writes. The gap table stays private; formatters never see it.
/// </summary>
internal sealed partial class FormatContext
{
    private readonly SemanticModel _semanticModel;
    private readonly Dictionary<ExpressionSyntax, bool> _staticPaths = [];

    internal FormatContext(
        GapTable gaps,
        FormattingOptions options,
        SyntaxTrivia newLine,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        Gaps = gaps;
        CurrentOwner = gaps.Root;
        Options = options;
        NewLine = newLine;
        _semanticModel = semanticModel;
        CancellationToken = cancellationToken;
    }

    internal FormattingOptions Options { get; }

    /// <summary>The configured or inferred line ending used for inserted breaks.</summary>
    private SyntaxTrivia NewLine { get; }

    internal CancellationToken CancellationToken { get; }

    private GapTable Gaps { get; }

    /// <summary>The root of the tree being formatted.</summary>
    internal SyntaxNode Root => Gaps.Root;

    /// <summary>
    /// The node whose formatter is deciding: the one being formatted, or the one whose multiline state is being
    /// predicted; the root before any formatter runs. Width scans see reduced siblings of it and its ancestors as
    /// written. It is ambient so the width queries formatters call do not each take the owner.
    /// </summary>
    internal SyntaxNode CurrentOwner { get; set; }

    /// <summary>
    /// Tests whether an expression is a static path prefix: a namespace or type that a member access qualifies,
    /// as in <c>System.Console</c>. Binds lazily and memoizes the result.
    /// </summary>
    internal bool IsStaticPath(ExpressionSyntax expression)
    {
        if (expression.Parent is not MemberAccessExpressionSyntax access
            || access.Expression != expression
            || !access.IsKind(SyntaxKind.SimpleMemberAccessExpression)
            || expression is not (
                SimpleNameSyntax
                or AliasQualifiedNameSyntax
                or PredefinedTypeSyntax
                or MemberAccessExpressionSyntax
            )
        )
        {
            return false;
        }

        if (!_staticPaths.TryGetValue(expression, out bool result))
        {
            result =
                _semanticModel.GetSymbolInfo(expression, CancellationToken).Symbol
                    is INamespaceSymbol or INamedTypeSymbol;

            _staticPaths[expression] = result;
        }

        return result;
    }

    /// <summary>Returns a part's first token with text, in O(log N) for nodes.</summary>
    internal SyntaxToken FirstToken(SyntaxNodeOrToken part) =>
        part.IsToken ? part.AsToken() : Gaps.GetFirstToken(part.AsNode()!);

    /// <summary>Returns a part's last token with text, in O(log N) for nodes.</summary>
    internal SyntaxToken LastToken(SyntaxNodeOrToken part) =>
        part.IsToken ? part.AsToken() : Gaps.GetLastToken(part.AsNode()!);

    /// <summary>Returns the token before <paramref name="token"/> in the file, or default at its start.</summary>
    internal SyntaxToken PreviousToken(SyntaxToken token)
    {
        int index = Gaps.IndexOf(token) - 1;

        while (index >= 0 && Gaps[index].Span.IsEmpty)
        {
            index--;
        }

        return index >= 0 ? Gaps[index] : default;
    }

    /// <summary>Returns the token after <paramref name="token"/> in the file, skipping zero-width tokens.</summary>
    internal SyntaxToken NextToken(SyntaxToken token)
    {
        int index = Gaps.IndexOf(token) + 1;

        while (index < Gaps.Count && Gaps[index].Span.IsEmpty)
        {
            index++;
        }

        return index < Gaps.Count ? Gaps[index] : default;
    }

    /// <summary>Returns a token's current text, including raw-string indentation overrides.</summary>
    internal string GetText(SyntaxToken token) => Gaps.GetTokenText(Gaps.IndexOf(token));

    /// <summary>Returns a token's current leading trivia.</summary>
    internal SyntaxTriviaList GetLeadingTrivia(SyntaxNodeOrToken part) =>
        Gaps.GetLeading(Gaps.IndexOf(FirstToken(part)));

    /// <summary>Returns a token's current trailing trivia.</summary>
    internal SyntaxTriviaList GetTrailingTrivia(SyntaxNodeOrToken part) =>
        Gaps.GetTrailing(Gaps.IndexOf(LastToken(part)));

    internal bool IsFrozenToken(SyntaxToken token) => Gaps.IsFrozenToken(Gaps.IndexOf(token));
}

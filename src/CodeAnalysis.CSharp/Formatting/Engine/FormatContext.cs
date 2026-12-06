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
    private readonly GapTable _gaps;

    /// <summary>The configured or inferred line ending used for inserted breaks.</summary>
    private readonly SyntaxTrivia _newLine;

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
        _gaps = gaps;
        Options = options;
        _newLine = newLine;
        _semanticModel = semanticModel;
        CancellationToken = cancellationToken;
    }

    internal FormattingOptions Options { get; }

    internal CancellationToken CancellationToken { get; }

    /// <summary>The root of the tree being formatted.</summary>
    internal SyntaxNode Root => _gaps.Root;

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
        part.IsToken ? part.AsToken() : _gaps.GetFirstToken(part.AsNode()!);

    /// <summary>Returns a part's last token with text, in O(log N) for nodes.</summary>
    internal SyntaxToken LastToken(SyntaxNodeOrToken part) =>
        part.IsToken ? part.AsToken() : _gaps.GetLastToken(part.AsNode()!);

    /// <summary>Returns the token before <paramref name="token"/> in the file, or default at its start.</summary>
    internal SyntaxToken PreviousToken(SyntaxToken token)
    {
        int index = _gaps.IndexOf(token) - 1;

        while (index >= 0 && _gaps[index].Span.IsEmpty)
        {
            index--;
        }

        return index >= 0 ? _gaps[index] : default;
    }

    /// <summary>Returns the token after <paramref name="token"/> in the file, skipping zero-width tokens.</summary>
    internal SyntaxToken NextToken(SyntaxToken token)
    {
        int index = _gaps.IndexOf(token) + 1;

        while (index < _gaps.Count && _gaps[index].Span.IsEmpty)
        {
            index++;
        }

        return index < _gaps.Count ? _gaps[index] : default;
    }

    /// <summary>Returns a token's current text, including raw-string indentation overrides.</summary>
    internal string GetText(SyntaxToken token) => _gaps.GetTokenText(_gaps.IndexOf(token));

    /// <summary>Returns a token's current leading trivia.</summary>
    internal SyntaxTriviaList GetLeadingTrivia(SyntaxNodeOrToken part) =>
        _gaps.GetLeading(_gaps.IndexOf(FirstToken(part)));

    /// <summary>Returns a token's current trailing trivia.</summary>
    internal SyntaxTriviaList GetTrailingTrivia(SyntaxNodeOrToken part) =>
        _gaps.GetTrailing(_gaps.IndexOf(LastToken(part)));

    internal bool IsFrozenToken(SyntaxToken token) => _gaps.IsFrozenToken(_gaps.IndexOf(token));
}

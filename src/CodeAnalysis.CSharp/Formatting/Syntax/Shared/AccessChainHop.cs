using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>
/// One access-chain hop: its owner (a member access, or the conditional access whose <c>?</c> leads it), the token
/// that leads the hop line (<c>.</c>, <c>-&gt;</c>, <c>!</c> or <c>?</c>), and its dot.
/// </summary>
internal sealed record AccessChainHop(
    ExpressionSyntax Owner,
    SyntaxToken LeadingToken,
    SyntaxToken DotToken
);

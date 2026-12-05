using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>
/// One access-chain hop: its owner (a member access, or the conditional access whose <c>?</c> leads it), the token
/// that leads the hop line (<c>.</c>, <c>-&gt;</c>, <c>!</c> or <c>?</c>), its dot and name, and whether a
/// <c>?</c> or <c>!</c> prefixes the dot.
/// </summary>
internal sealed class AccessChainHop(
    ExpressionSyntax owner,
    SyntaxToken leadingToken,
    SyntaxToken dotToken,
    SimpleNameSyntax name,
    bool prefixed
)
{
    internal ExpressionSyntax Owner { get; } = owner;

    internal SyntaxToken LeadingToken { get; } = leadingToken;

    internal SyntaxToken DotToken { get; } = dotToken;

    internal SimpleNameSyntax Name { get; } = name;

    internal bool Prefixed { get; } = prefixed;
}

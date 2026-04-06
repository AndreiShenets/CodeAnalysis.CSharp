using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxNodeOrTokenExtensions
{
    extension(SyntaxNode node)
    {
        internal SyntaxNodeOrToken AsSyntaxNodeOrToken() => node;
    }

    extension(SyntaxToken token)
    {
        internal SyntaxNodeOrToken AsSyntaxNodeOrToken() => token;
    }
}

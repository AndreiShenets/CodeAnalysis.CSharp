using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class StructDeclarationSyntaxExtensions
{
    internal static (StructDeclarationSyntax Node, bool Changed) ReformatLayout(
        this StructDeclarationSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    ) =>
        node.ReformatSingleKeywordTypeLayout(options, indentationWalker, newLine, cancellationToken);
}

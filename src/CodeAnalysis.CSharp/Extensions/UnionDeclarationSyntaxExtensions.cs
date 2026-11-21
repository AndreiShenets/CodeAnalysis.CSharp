#if ROSLYN_5_12_OR_GREATER
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class UnionDeclarationSyntaxExtensions
{
    internal static (UnionDeclarationSyntax Node, bool Changed) ReformatLayout(
        this UnionDeclarationSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    ) =>
        node.ReformatSingleKeywordTypeLayout(options, indentationWalker, newLine, cancellationToken);
}
#endif

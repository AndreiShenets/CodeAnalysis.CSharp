using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

public static class BlockSyntaxExtensions
{
    extension(BlockSyntax body)
    {
        public bool HasChildrenOrComments(CancellationToken cancellationToken) =>
            body.ChildNodes().Any()
            || ((SyntaxNodeOrToken)body.OpenBraceToken).HasMultilineTrailingTrivia(cancellationToken)
            || ((SyntaxNodeOrToken)body.CloseBraceToken).HasMultilineLeadingTrivia(cancellationToken);
    }
}

using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

public static class BlockSyntaxExtensions
{
    extension(BlockSyntax body)
    {
        public bool HasChildrenOrComments(CancellationToken cancellationToken) =>
            body.ChildNodes().Any()
            || body.OpenBraceToken.AsSyntaxNodeOrToken().HasMultilineTrailingTrivia(cancellationToken)
            || body.CloseBraceToken.AsSyntaxNodeOrToken().HasMultilineLeadingTrivia(cancellationToken);
    }
}

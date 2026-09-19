using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

public static class CSharpSyntaxTreeExtensions
{
    extension(CSharpSyntaxTree)
    {
        public static TSyntax ParseFirst<TSyntax>(string source) =>
            CSharpSyntaxTree
                .ParseText(source)
                .FindFirst<TSyntax>();
    }

    extension(SyntaxTree tree)
    {
        public TSyntax FindFirst<TSyntax>()
            => tree
                .GetRoot()
                .DescendantNodes()
                .OfType<TSyntax>()
                .Single();
    }
}

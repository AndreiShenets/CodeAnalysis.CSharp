using System;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_returns_zero_for_default_and_parentless_tokens()
    {
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(default)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(SyntaxFactory.Identifier("M"))).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(SyntaxFactory.CompilationUnit().EndOfFileToken)).IsEqualTo(0u);
    }

    [Test]
    public async Task UpdateKey_preserves_cached_token_context_for_parentless_replacement()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        void M() { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        SyntaxToken replacement = SyntaxFactory.Identifier("N");
        walker.UpdateKey(node.Identifier, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_and_UpdateKey_honor_cancellation_for_cached_tokens()
    {
        using CancellationTokenSource cancellation = new();
        StructuralHonestyIndentationWalker walker = new(cancellation.Token);
        SyntaxToken token = SyntaxFactory.Identifier("M");
        await Assert.That(walker.GetIndentCount(token)).IsEqualTo(0u);
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => walker.GetIndentCount(token));
        Assert.Throws<OperationCanceledException>(() => walker.GetIndentCount(default));
        Assert.Throws<OperationCanceledException>(() => walker.UpdateKey(token, SyntaxFactory.Identifier("N")));
    }

    [Test]
    public async Task GetIndentCount_returns_zero_for_RootNode()
    {
        SyntaxNode root = SyntaxFactory.CompilationUnit();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(root);

        await Assert.That(indentCount).IsEqualTo(0u);
    }
}

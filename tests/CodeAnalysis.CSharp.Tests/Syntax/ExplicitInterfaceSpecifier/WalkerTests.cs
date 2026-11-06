using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExplicitInterfaceSpecifier;

public class WalkerTests
{
    [Test]
    public async Task GetIndentCount_for_inline_specifier_uses_starting_line_not_horizontal_column()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C : System.IDisposable
                {
                    void System.IDisposable
                .
                Dispose()
                    { }
                }
                """
            );

        ExplicitInterfaceSpecifierSyntax specifier = method.ExplicitInterfaceSpecifier!;
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(method.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(specifier.DotToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(specifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(method.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_continued_specifier_ignores_name_descendant_lines_and_query_order()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C : System.IDisposable
                {
                    void
                        System.
                 IDisposable
                .
                Dispose()
                    { }
                }
                """
            );

        ExplicitInterfaceSpecifierSyntax specifier = method.ExplicitInterfaceSpecifier!;
        StructuralHonestyIndentationWalker tokenFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker specifierFirst = new(CancellationToken.None);

        await Assert.That(tokenFirst.GetIndentCount(method.Identifier)).IsEqualTo(3u);
        await Assert.That(tokenFirst.GetIndentCount(specifier.DotToken)).IsEqualTo(3u);
        await Assert.That(tokenFirst.GetIndentCount(specifier)).IsEqualTo(2u);
        await Assert.That(tokenFirst.GetIndentCount(method.ParameterList)).IsEqualTo(3u);

        await Assert.That(specifierFirst.GetIndentCount(specifier)).IsEqualTo(2u);
        await Assert.That(specifierFirst.GetIndentCount(specifier.DotToken)).IsEqualTo(3u);
        await Assert.That(specifierFirst.GetIndentCount(method.Identifier)).IsEqualTo(3u);
        await Assert.That(specifierFirst.GetIndentCount(method.ParameterList)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_identifier_inline_with_separated_dot_uses_the_dot_line_baseline()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable
                .Dispose()
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(method.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(method.Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(method.ExplicitInterfaceSpecifier!.DotToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_explicit_operator_and_attached_sign_and_list_follows_specifier_continuation()
    {
        ClassDeclarationSyntax host =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                interface I<T> where T : I<T>
                {
                    static abstract T operator -(T value);
                }

                class C : I<C>
                {
                    static C
                        I<C>.
                operator -(C value) => value;
                }
                """
            );

        OperatorDeclarationSyntax node = (OperatorDeclarationSyntax)host.Members[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.OperatorToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.OperatorKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ExplicitInterfaceSpecifier)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_explicit_conversion_type_and_attached_list_follows_separated_operator()
    {
        ClassDeclarationSyntax host =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                interface I<T> where T : I<T>
                {
                    static abstract implicit operator int(T value);
                }

                class C : I<C>
                {
                    static implicit
                        I<C>.
                operator int(C value) => 0;
                }
                """
            );

        ConversionOperatorDeclarationSyntax node = (ConversionOperatorDeclarationSyntax)host.Members[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.OperatorKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ExplicitInterfaceSpecifier)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_indexer_this_follows_continued_specifier()
    {
        ClassDeclarationSyntax host =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                interface I
                {
                    int this[int index] { get; }
                }

                class C : I
                {
                    int
                        I.
                this[int index] => 0;
                }
                """
            );

        IndexerDeclarationSyntax node = (IndexerDeclarationSyntax)host.Members[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ThisKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ExplicitInterfaceSpecifier)).IsEqualTo(2u);
    }
}

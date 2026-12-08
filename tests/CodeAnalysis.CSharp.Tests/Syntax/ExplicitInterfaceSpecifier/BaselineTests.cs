using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExplicitInterfaceSpecifier;

public class BaselineTests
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
        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(method.Identifier))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(specifier.DotToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(specifier))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(method.ParameterList))
            .IsEqualTo(2u);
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
        StructuralBaselines tokenFirst = new();
        StructuralBaselines specifierFirst = new();

        await Assert.That(tokenFirst.GetBaseline(method.Identifier))
            .IsEqualTo(3u);

        await Assert.That(tokenFirst.GetBaseline(specifier.DotToken))
            .IsEqualTo(3u);

        await Assert.That(tokenFirst.GetBaseline(specifier))
            .IsEqualTo(2u);

        await Assert
            .That(tokenFirst.GetBaseline(method.ParameterList))
            .IsEqualTo(3u);

        await Assert.That(specifierFirst.GetBaseline(specifier))
            .IsEqualTo(2u);

        await Assert
            .That(specifierFirst.GetBaseline(specifier.DotToken))
            .IsEqualTo(3u);

        await Assert
            .That(specifierFirst.GetBaseline(method.Identifier))
            .IsEqualTo(3u);

        await Assert
            .That(specifierFirst.GetBaseline(method.ParameterList))
            .IsEqualTo(3u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(method.ParameterList))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(method.Identifier))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(method.ExplicitInterfaceSpecifier!.DotToken))
            .IsEqualTo(3u);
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
        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.OperatorToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.OperatorKeyword))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.ExplicitInterfaceSpecifier))
            .IsEqualTo(2u);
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
        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.Type))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.OperatorKeyword))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.ExplicitInterfaceSpecifier))
            .IsEqualTo(2u);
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
        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(node.ThisKeyword))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.ExplicitInterfaceSpecifier))
            .IsEqualTo(2u);
    }
}

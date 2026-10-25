using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.MethodDeclaration.Body;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_return_correct_value_for_single_line_in_class_declaration()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static void M<T>(T param1, T param2) { }
                }
                """
            );

        BlockSyntax body = node.Body ?? throw new UnreachableException();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(body);

        await Assert.That(indentCount).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_return_correct_value_for_canonical_multiline_in_class_declaration()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static void M<T>(T param1, T param2) 
                    {
                    }
                }
                """
            );

        BlockSyntax body = node.Body ?? throw new UnreachableException();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(body);

        await Assert.That(indentCount).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_body_after_fully_split_header()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                        static
                        void
                        M
                        <T, U>
                        (T first, U second)
                            where T : class
                            where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_inline_body_after_continued_constraints()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void
                        M<T>()
                            where T : class { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_body_ignores_multiline_parameter_delimiter_indentation()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(
                int value
                                )
                            { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_body_after_attributes_comments_and_directives()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    [System.Obsolete]
                    void M()

                #region Body
                    /* body
                explanation */
                { }
                #endregion
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_body_after_multiline_return_type()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    (int First,
                        int Second) M()
                    { return (1, 2); }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }
    [Test]
    public async Task GetIndentCount_for_inline_body_with_tabs()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	void M()	{ }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_body_after_split_header_with_tabs()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	void
                		M<T>()
                			where T : class
                	{ }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_body_with_mixed_indentation()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                	void M()
                 	 	{ }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Body)).IsEqualTo(1u);
    }
}

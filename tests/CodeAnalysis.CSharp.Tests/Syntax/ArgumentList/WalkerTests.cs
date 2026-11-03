using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class WalkerTests
{
    [Test]
    public async Task Creation_list_inherits_continued_type_start_not_generic_closing_line()
    {
        ArgumentListSyntax arguments =
            CSharpSyntaxTree.ParseFirst<ArgumentListSyntax>(
                """
                class C
                {
                    object value = new
                        System.Tuple<
                int, int>(
                1
                ,
                2
                );
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(arguments)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(arguments.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(arguments.Arguments[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(arguments.Arguments.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(arguments.CloseParenToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task Detached_invocation_list_uses_host_continuation_and_list_relative_offsets()
    {
        ArgumentListSyntax arguments =
            CSharpSyntaxTree.ParseFirst<ArgumentListSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Math.Max
                            (
                1
                ,
                2
                );
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(arguments)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(arguments.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(arguments.Arguments[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(arguments.Arguments.GetSeparator(0))).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(arguments.CloseParenToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task Initializer_list_entries_commas_and_closer_use_opener_offsets()
    {
        ArgumentListSyntax arguments =
            CSharpSyntaxTree.ParseFirst<ArgumentListSyntax>(
                """
                class C : System.Exception
                {
                    C()
                        : base(
                "message"
                ,
                null
                ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(arguments)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(arguments.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(arguments.Arguments[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(arguments.Arguments.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(arguments.Arguments[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(arguments.CloseParenToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task Constructor_replacement_recalculates_list_baseline_after_initializer_movement()
    {
        ConstructorDeclarationSyntax constructor =
            CSharpSyntaxTree.ParseFirst<ConstructorDeclarationSyntax>(
                """
                class C : System.Exception
                {
                    C() : base("message") { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(constructor.Initializer!.ArgumentList)).IsEqualTo(1u);

        ConstructorDeclarationSyntax replacement =
            constructor.WithInitializer(
                constructor.Initializer.WithColonToken(
                    constructor.Initializer.ColonToken.WithLeadingTrivia(SyntaxFactory.EndOfLine("\n"))
                )
            );

        walker.UpdateKey(constructor, replacement);

        await Assert.That(walker.GetIndentCount(replacement.Initializer!.ArgumentList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Initializer.ThisOrBaseKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Body!)).IsEqualTo(1u);
    }
}

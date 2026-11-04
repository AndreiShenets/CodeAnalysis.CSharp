using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrimaryConstructorBaseType;

public class WalkerTests
{
    [Test]
    public async Task Attached_arguments_inherit_entry_type_start_not_multiline_type_last_token()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B<T>(int first, int second) { }
                class Outer
                {
                    class
                        C(int value)
                            : B<
                int
                >(
                value
                ,
                value
                )
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(entry.ArgumentList.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.Arguments.GetSeparator(0))).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.Arguments[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.Arguments[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.Type.GetLastToken())).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(entry)).IsEqualTo(3u);
    }

    [Test]
    public async Task Protected_detached_arguments_use_ordinary_continuation_below_entry_type_start()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B(int first, int second) { }
                class Outer
                {
                    class
                        C(int value)
                            : B // arguments
                (
                value
                ,
                value
                )
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(entry.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.OpenParenToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.Arguments[0])).IsEqualTo(5u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.Arguments.GetSeparator(0))).IsEqualTo(5u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.CloseParenToken)).IsEqualTo(4u);
    }

    [Test]
    public async Task Protected_detached_opener_ignores_multiline_type_closing_line()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                record B<T>(int Value);
                class Outer
                {
                    record
                        C(int Value) : B<
                int> // arguments
                (Value);
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(entry.ArgumentList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.Type)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(entry)).IsEqualTo(2u);
    }

    [Test]
    public async Task Inline_entry_and_attached_arguments_share_inline_colon_baseline()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B(int value) { }
                class Outer
                {
                    class C(int value) : B(
                value
                ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(entry.ArgumentList.Arguments[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.CloseParenToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(entry.Type)).IsEqualTo(1u);
    }

    [Test]
    public async Task Whitespace_detached_opener_reports_current_continuation_without_predicting_join()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B(int value) { }
                class Outer
                {
                    class C(int value)
                        : B
                (value)
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(entry.ArgumentList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.ArgumentList.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(entry.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task Entry_replacement_recalculates_argument_baseline_after_opener_join()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B(int value) { }
                class Outer
                {
                    class C(int value)
                        : B
                            (value)
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(entry.ArgumentList)).IsEqualTo(3u);

        PrimaryConstructorBaseTypeSyntax replacement =
            entry.WithType(entry.Type.WithoutTrailingTrivia())
                .WithArgumentList(
                    entry.ArgumentList.WithOpenParenToken(
                        entry.ArgumentList.OpenParenToken.WithLeadingTrivia()
                    )
                );

        walker.UpdateKey(entry, replacement);

        await Assert.That(walker.GetIndentCount(replacement.ArgumentList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.ArgumentList.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Type)).IsEqualTo(2u);
    }

    [Test]
    public async Task Declaration_replacement_recalculates_attached_argument_baseline_after_entry_movement()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                namespace N
                {
                    class C(int value) : B(value) { }
                }
                class B(int value) { }
                """
            );

        ClassDeclarationSyntax declaration = (ClassDeclarationSyntax)entry.Parent!.Parent!;
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(entry.ArgumentList)).IsEqualTo(1u);

        ClassDeclarationSyntax replacement =
            declaration.WithBaseList(
                declaration.BaseList!.WithColonToken(
                    declaration.BaseList.ColonToken.WithLeadingTrivia(SyntaxFactory.EndOfLine("\n"))
                )
            );

        walker.UpdateKey(declaration, replacement);

        PrimaryConstructorBaseTypeSyntax movedEntry = (PrimaryConstructorBaseTypeSyntax)replacement.BaseList!.Types[0];

        await Assert.That(walker.GetIndentCount(movedEntry.ArgumentList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(movedEntry.ArgumentList.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(movedEntry.Type)).IsEqualTo(2u);
    }
}

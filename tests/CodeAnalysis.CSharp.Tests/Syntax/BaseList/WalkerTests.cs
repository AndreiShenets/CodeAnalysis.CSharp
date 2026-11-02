using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BaseList;

public class WalkerTests
{
    [Test]
    public async Task Separated_entries_and_commas_use_continued_name_plus_one()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                interface IFirst { }
                interface ISecond { }
                class Outer
                {
                    class
                        C
                        : IFirst
                ,
                ISecond
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Types[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Types.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.ColonToken)).IsEqualTo(3u);

        // The list supplies the name anchor; its colon and entries retain their visible start levels.
        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(2u);
    }

    [Test]
    public async Task Inline_colon_inherits_primary_parameter_component_start_not_its_closing_line()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                class B(int value) { }
                interface IMarker { }
                class Outer
                {
                    class
                        C(
                int value
                ) : B(value), IMarker
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Types.GetSeparator(0))).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Types[1])).IsEqualTo(2u);
    }

    [Test]
    public async Task Trailing_colon_and_inline_first_entry_share_header_baseline_before_flat_separated_entry()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                interface IFirst { }
                interface ISecond { }
                class Outer
                {
                    class C : IFirst,
                ISecond
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Types[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Types.GetSeparator(0))).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.ColonToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(1u);
    }

    [Test]
    public async Task Protected_first_entry_after_leading_colon_uses_flat_declaration_continuation()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                class Outer
                {
                    class C
                        : // base type
                object
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.ColonToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task First_entry_separated_after_trailing_colon_uses_declaration_continuation()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                class Outer
                {
                    class C :
                object
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.ColonToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(2u);
    }

    [Test]
    public async Task Separated_colon_and_entries_follow_name_not_multiline_primary_parameter_closer()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                class B(int value) { }
                interface IMarker { }
                class Outer
                {
                    class
                        C(
                int value
                )
                : B(value)
                ,
                IMarker
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Types.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Types[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.ColonToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task Inline_colon_inherits_detached_type_parameter_component_start()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                class Outer
                {
                    class C
                        <
                T
                > : object
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(1u);
    }

    [Test]
    [Arguments<string>("class")]
    [Arguments<string>("struct")]
    [Arguments<string>("interface")]
    [Arguments<string>("record")]
    [Arguments<string>("record class")]
    [Arguments<string>("record struct")]
    public async Task Both_colon_positions_use_name_relative_continuations_in_every_type_declaration_host(string kind)
    {
        NamespaceDeclarationSyntax host =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                $$"""
                interface IMarker { }
                namespace N
                {
                    {{kind}}
                        C
                            : IMarker
                    { }

                    {{kind}}
                        D :
                            IMarker
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BaseListSyntax leading = ((BaseTypeDeclarationSyntax)host.Members[0]).BaseList!;
        BaseListSyntax trailing = ((BaseTypeDeclarationSyntax)host.Members[1]).BaseList!;

        await Assert.That(walker.GetIndentCount(leading.Types[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(leading.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(leading)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(trailing.Types[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(trailing.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(trailing)).IsEqualTo(2u);
    }

    [Test]
    public async Task Enum_underlying_type_uses_name_relative_continuation_for_both_colon_positions()
    {
        NamespaceDeclarationSyntax host =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    enum
                        E
                            : byte
                    { Value }

                    enum
                        F :
                            byte
                    { Value }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BaseListSyntax leading = ((EnumDeclarationSyntax)host.Members[0]).BaseList!;
        BaseListSyntax trailing = ((EnumDeclarationSyntax)host.Members[1]).BaseList!;

        await Assert.That(walker.GetIndentCount(leading.Types[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(leading.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(leading)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(trailing.Types[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(trailing.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(trailing)).IsEqualTo(2u);
    }

    [Test]
    public async Task Declaration_replacement_recalculates_entry_baselines_after_colon_movement()
    {
        ClassDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                namespace N
                {
                    class C : object { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(declaration.BaseList!.Types[0])).IsEqualTo(1u);

        ClassDeclarationSyntax replacement =
            declaration.WithBaseList(
                declaration.BaseList.WithColonToken(
                    declaration.BaseList.ColonToken.WithLeadingTrivia(SyntaxFactory.EndOfLine("\n"))
                )
            );

        walker.UpdateKey(declaration, replacement);

        await Assert.That(walker.GetIndentCount(replacement.BaseList!.Types[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.BaseList.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.BaseList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(1u);
    }

    [Test]
    public async Task Detached_list_replacement_retains_separately_transferred_colon_entry_and_comma_context()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                interface IFirst { }
                interface ISecond { }
                namespace N
                {
                    class C
                        : IFirst
                        ,
                        ISecond
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BaseListSyntax replacement = list.WithColonToken(list.ColonToken.WithTrailingTrivia(SyntaxFactory.Space));

        // The unchanged direct parts lose their declaration source when the list detaches.
        walker.UpdateKey(list, replacement);
        walker.UpdateKey(list.ColonToken, replacement.ColonToken);
        walker.UpdateKey(list.Types.GetSeparator(0), replacement.Types.GetSeparator(0));
        walker.UpdateKey(list.Types[1], replacement.Types[1]);

        await Assert.That(walker.GetIndentCount(replacement.Types[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Types.GetSeparator(0))).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Types[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(1u);
    }

    [Test]
    public async Task Inline_and_separated_commas_ignore_primary_base_argument_closing_line()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                class B(int value) { }
                interface IFirst { }
                interface ISecond { }
                class Outer
                {
                    class C(int value) : B // arguments
                (
                value
                ), IFirst
                ,
                ISecond
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Types[2])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Types.GetSeparator(1))).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Types[1])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Types.GetSeparator(0))).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Types[0])).IsEqualTo(1u);
    }
}

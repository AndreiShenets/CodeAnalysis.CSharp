using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BaseList;

public class BaselineTests
{
    [Test]
    public async Task Separated_entries_and_commas_use_leading_colon_line_plus_one()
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.Types[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(list.Types.GetSeparator(0)))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.ColonToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(3u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.ColonToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.Types.GetSeparator(0)))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Types[1]))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.Types[1]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(list.Types.GetSeparator(0)))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.ColonToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task Protected_first_entry_after_leading_colon_uses_colon_line_plus_one()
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.ColonToken))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.ColonToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(list.Types.GetSeparator(0)))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(list.Types[1]))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.ColonToken))
            .IsEqualTo(3u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.ColonToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();
        BaseListSyntax leading = ((BaseTypeDeclarationSyntax)host.Members[0]).BaseList!;
        BaseListSyntax trailing = ((BaseTypeDeclarationSyntax)host.Members[1]).BaseList!;

        await Assert.That(baselines.GetBaseline(leading.Types[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(leading.ColonToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(leading))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(trailing.Types[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(trailing.ColonToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(trailing))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();
        BaseListSyntax leading = ((EnumDeclarationSyntax)host.Members[0]).BaseList!;
        BaseListSyntax trailing = ((EnumDeclarationSyntax)host.Members[1]).BaseList!;

        await Assert.That(baselines.GetBaseline(leading.Types[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(leading.ColonToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(leading))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(trailing.Types[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(trailing.ColonToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(trailing))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.Types[2]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.Types.GetSeparator(1)))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Types[1]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(list.Types.GetSeparator(0)))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Types[0]))
            .IsEqualTo(1u);
    }
}

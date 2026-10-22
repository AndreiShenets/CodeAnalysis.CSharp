using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

[Skip("All current test classes are temporarily skipped.")]
public class HostTests
{
    [Test]
    public Task No_diagnostic_for_one_entry_in_every_valid_host() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            class C : IFirst { }
            struct S : IFirst { }
            interface I : IFirst { }
            record class R : IFirst;
            record struct V : IFirst;
            enum E : byte { Value }
            """
        );

    [Test]
    public Task No_diagnostic_for_two_inline_entries_in_every_valid_host() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            class C : IFirst, ISecond { }
            struct S : IFirst, ISecond { }
            interface I : IFirst, ISecond { }
            record class R : IFirst, ISecond;
            record struct V : IFirst, ISecond;
            """
        );

    [Test]
    public Task No_diagnostic_for_two_entry_leading_continuations_in_every_valid_host() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            class C
                : IFirst, ISecond
            { }
            struct S
                : IFirst, ISecond
            { }
            interface I
                : IFirst, ISecond
            { }
            record class R
                : IFirst, ISecond;
            record struct V
                : IFirst, ISecond;
            enum E
                : byte
            { Value }
            """
        );

    [Test]
    public Task Diagnostic_for_three_short_entries_on_unformatted_struct_host() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓interface IFirst { }
            interface ISecond { }
            interface IThird { }
            struct S : IFirst, ISecond, IThird { }↑
            """
        );

    [Test]
    public Task Diagnostic_for_single_misindented_enum_entry() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓enum E :
            byte
            { Value }↑
            """
        );

    // These are base-list-only results: the declaration's colon and exterior body stay authored.
    [Test]
    public Task Fix_three_entries_in_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                class C : IFirst, ISecond, IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                class C : IFirst,
                    ISecond,
                    IThird
                { }
                """
            );

    [Test]
    public Task Fix_three_entries_in_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                struct S
                    : IFirst, ISecond, IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                struct S
                    : IFirst,
                    ISecond,
                    IThird
                { }
                """
            );

    [Test]
    public Task Fix_three_entries_in_interface() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                interface I :
                IFirst, ISecond, IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                interface I :
                    IFirst,
                    ISecond,
                    IThird
                { }
                """
            );

    [Test]
    public Task Fix_three_entries_in_record_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record class R : IFirst, ISecond, IThird;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record class R : IFirst,
                    ISecond,
                    IThird;
                """
            );

    [Test]
    public Task Fix_three_entries_in_record_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record struct R
                    : IFirst, ISecond, IThird;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record struct R
                    : IFirst,
                    ISecond,
                    IThird;
                """
            );

    [Test]
    public Task Fix_enum_integral_entry_indentation_without_outer_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E :

                byte

                  { Value }↑
                """,
                """
                enum E :
                    byte

                  { Value }
                """
            );

    [Test]
    public Task Fix_enum_leading_colon_joins_single_integral_entry() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E
                    :

                ulong
                { Value }↑
                """,
                """
                enum E
                    : ulong
                { Value }
                """
            );

    [Test]
    public Task Fix_partial_chopping_after_first_entry_chops_remaining_pair() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                interface I : IFirst,
                    ISecond, IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                interface I : IFirst,
                    ISecond,
                    IThird
                { }
                """
            );

    [Test]
    public Task Fix_partial_chopping_before_final_entry_chops_initial_pair() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record R
                    : IFirst, ISecond,
                  IThird;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record R
                    : IFirst,
                    ISecond,
                    IThird;
                """
            );

    [Test]
    public Task Fix_leading_join_removes_multiline_trigger_for_fitting_pair() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                struct S
                    :

                 	
                IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                struct S
                    : IFirst, ISecond
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_multiline_preceding_header_and_fitting_pair() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            public
                class C
                : IFirst, ISecond
            { }
            """
        );

    [Test]
    public Task Fix_nested_entries_use_declaration_plus_one_not_continued_name_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                class Outer
                {
                    public class
                        Inner
                        : IFirst, ISecond, IThird
                    { }
                }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                class Outer
                {
                    public class
                        Inner
                        : IFirst,
                        ISecond,
                        IThird
                    { }
                }
                """
            );

    [Test]
    public Task Fix_primary_parameter_closer_does_not_deepen_base_entries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record R(
                    int Value
                )
                    : IFirst, ISecond, IThird;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                record R(
                    int Value
                )
                    : IFirst,
                    ISecond,
                    IThird;
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_three_entry_lists_and_trailing_single_entry() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            interface IThird { }
            class C : IFirst,
                ISecond,
                IThird
            { }
            record R :
                IFirst,
                ISecond,
                IThird;
            enum E :
                long
            { Value }
            """
        );
}

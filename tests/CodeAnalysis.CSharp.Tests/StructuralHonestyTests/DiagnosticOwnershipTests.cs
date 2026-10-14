using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests;

public sealed class DiagnosticOwnershipTests
{
    [Test]
    public Task Fix_constructor_only_under_supported_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S
                {
                    ↓public
                    S() { }↑
                }
                """,
                """
                struct S
                {
                    public
                        S()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_interface_static_constructor_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface I
                {
                    ↓static
                    I() { }↑
                }
                """,
                """
                interface I
                {
                    static
                        I()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_block_interior_only_under_correct_method_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    ↓{ return; }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_parameter_list_only_under_correct_multiline_method_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    void M↓(
                    int first, int second
                    )↑
                    { }
                }
                """,
                """
                class C
                {
                    void M(
                        int first,
                        int second
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_sibling_constructors_from_original_spans_in_one_rewrite() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S
                {
                    ↓public
                    S() { }↑

                    ↓public
                    S(int value) { }↑
                }
                """,
                """
                struct S
                {
                    public
                        S()
                    { }

                    public
                        S(int value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_nested_struct_member_only_without_ancestor_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct Outer
                {
                    public struct Inner
                    {
                        ↓public
                        Inner() { }↑
                    }
                }
                """,
                """
                struct Outer
                {
                    public struct Inner
                    {
                        public
                            Inner()
                        { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_method_placement_and_block_interior_report_both_owners() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M() ↓{ return; }↑↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_parent_body_width_placement_without_parameter_list_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M(int first, int second) { }↑
                }
                """,
                """
                class C
                {
                    void M(int first, int second)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_arrow_interior_only_under_correct_method_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    void M() ↓=>
                System.GC.KeepAlive(1)↑;
                }
                """,
                """
                class C
                {
                    void M() =>
                        System.GC.KeepAlive(1);
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_arrow_interior_under_unformatted_property() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int P =>
            0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_accepted_parent_and_child_layouts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S
            {
                public
                    S()
                { }

                void M(
                    int first,
                    int second
                )
                {
                    return;
                }
            }
            """
        );
}

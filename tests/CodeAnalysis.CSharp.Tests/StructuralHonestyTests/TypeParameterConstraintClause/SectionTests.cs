using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class SectionTests
{
    [Test]
    public Task Diagnostic_for_section_placement_without_clause_interior_changes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T, U>
                ↓where T
                    : class,
                    new()↑ ↓where U : class↑
            { }
            """
        );

    [Test]
    public Task Fix_class_moves_inline_sibling_before_formatting_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T, U>
                    ↓where T
                        : class,
                        new()↑ ↓where U : class,
                new()↑
                { }
                """,
                """
                class C<T, U>
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_struct_expands_section_before_clause_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S<T, U> ↓where T : class,
                new()↑ ↓where U : class↑ { }
                """,
                """
                struct S<T, U>
                    where T
                        : class,
                        new()
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_interface_expands_section_before_clause_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface I<T, U> ↓where T : class,
                new()↑ ↓where U : class↑ { }
                """,
                """
                interface I<T, U>
                    where T
                        : class,
                        new()
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_record_class_expands_section_before_clause_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record class R<T, U> ↓where T : class,
                new()↑ ↓where U : class↑;
                """,
                """
                record class R<T, U>
                    where T
                        : class,
                        new()
                    where U : class;
                """
            );

    [Test]
    public Task Fix_record_struct_expands_section_before_clause_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record struct R<T, U> ↓where T : class,
                new()↑ ↓where U : class↑;
                """,
                """
                record struct R<T, U>
                    where T
                        : class,
                        new()
                    where U : class;
                """
            );

    [Test]
    public Task Fix_delegate_expands_section_and_preserves_terminator_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D<T, U>() ↓where T : class,
                new()↑ ↓where U : class↑
                  ;
                """,
                """
                delegate void D<T, U>()
                    where T
                        : class,
                        new()
                    where U : class
                  ;
                """
            );

    [Test]
    public Task Fix_extension_block_expands_section_before_clause_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T, U>(T value) ↓where T : class,
                new()↑ ↓where U : class↑
                    { }
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>(T value)
                        where T
                            : class,
                            new()
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_local_function_expands_section_before_clause_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        void Local<T, U>() where T : class,
                new() where U : class { }
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where T
                                : class,
                                new()
                            where U : class { }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_aligned_multiline_section_across_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T, U>
                where T : class
                where U : class
            { }

            struct S<T, U>
                where T : class
                where U : class
            { }

            interface I<T, U>
                where T : class
                where U : class
            { }

            record R<T, U>
                where T : class
                where U : class;

            record struct V<T, U>
                where T : class
                where U : class;

            delegate void D<T, U>()
                where T : class
                where U : class;

            static class Extensions
            {
                extension<T, U>(T value)
                    where T : class
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_fitting_inline_sections_across_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T, U> where T : class where U : class { }
            struct S<T, U> where T : class where U : class { }
            interface I<T, U> where T : class where U : class { }
            record R<T, U> where T : class where U : class;
            record struct V<T, U> where T : class where U : class;
            delegate void D<T, U>() where T : class where U : class;
            static class Extensions
            {
                extension<T, U>(T value) where T : class where U : class { }
            }
            """
        );

    [Test]
    public Task Fix_authored_sibling_break_moves_the_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T, U> ↓where T : class↑
                    ↓where U : class↑ { }
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_three_clauses_expand_without_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D<T, U, V>() ↓where T : class↑ ↓where U : class↑ ↓where V : class↑;
                """,
                """
                delegate void D<T, U, V>()
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    public Task Fix_multiline_preceding_header_requires_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<
                    T,
                    U
                > ↓where T : class↑ ↓where U : class↑ { }
                """,
                """
                class C<
                    T,
                    U
                >
                    where T : class
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_section_width_movement_avoids_generic_list_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C↓<T, U>↑ ↓where T : class, new()↑ ↓where U : class, new()↑ { }
                """,
                """
                class C<T, U>
                    where T : class, new()
                    where U : class, new() { }
                """
            );

    [Test]
    public Task Fix_rightmost_clause_expands_after_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C↓<T, U>↑ ↓where T : class, new()↑ ↓where U : class, System.IDisposable, new()↑
                { }
                """,
                """
                class C<T, U>
                    where T : class, new()
                    where U
                        : class,
                        System.IDisposable,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_section_boundary_gaps_and_comments_preserves_final_exterior_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T, U> // header


                // first clause
                ↓where T : class↑ // T

                // second clause
                ↓where U : class↑

                  { }
                """,
                """
                class C<T, U> // header
                    // first clause
                    where T : class // T
                    // second clause
                    where U : class

                  { }
                """
            );

    [Test]
    public Task Fix_section_boundary_directives_with_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("REFERENCE")
            .VerifyAsync(
                """
                class C<T, U> ↓where T : class↑
                 #if REFERENCE

                ↓where U : class↑
                 #else
                  where U : struct /* disabled */

                 #endif
                { }
                """,
                """
                class C<T, U>
                    where T : class
                 #if REFERENCE
                    where U : class
                 #else
                  where U : struct /* disabled */

                 #endif
                { }
                """
            );

    [Test]
    public Task Fix_section_boundary_directives_without_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                class C<T, U> ↓where T : class↑
                 #if REFERENCE
                  where U : class /* disabled */

                 #else

                ↓where U : struct↑
                 #endif
                { }
                """,
                """
                class C<T, U>
                    where T : class
                 #if REFERENCE
                  where U : class /* disabled */

                 #else
                    where U : struct
                 #endif
                { }
                """
            );

    [Test]
    public Task Fix_tab_section_baseline_precedes_clause_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C<T, U>
                    ↓where T
                        : class,
                        new()↑ ↓where U : class,
                new()↑
                { }
                """,
                """
                class C<T, U>
                	where T
                		: class,
                		new()
                	where U
                		: class,
                		new()
                { }
                """
            );

    [Test]
    public Task Fix_delegated_multiline_constraint_moves_sibling_without_shifting_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T, U> ↓where T : System.Collections.Generic.IEnumerable<
                  U
                  >↑ ↓where U : class↑
                { }
                """,
                """
                class C<T, U>
                    where T
                        : System.Collections.Generic.IEnumerable<
                  U
                  >
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_delegate_section_width_movement_avoids_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                delegate void D↓<T>↑↓(int first, int second)↑ ↓where T : class↑;
                """,
                """
                delegate void D<T>(int first, int second)
                    where T : class;
                """
            );
}

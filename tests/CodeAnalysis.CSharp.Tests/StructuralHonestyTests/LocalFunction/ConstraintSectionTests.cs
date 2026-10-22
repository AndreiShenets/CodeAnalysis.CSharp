using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

[Skip("All current test classes are temporarily skipped.")]
public class ConstraintSectionTests
{
    [Test]
    public Task No_diagnostic_for_fitting_one_or_two_inline_clauses_with_multiple_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    void One<T>() where T : class, System.IDisposable, new() { }
                    T Two<T, U>() where T : class, new() where U : struct => new T();
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_aligned_section_preserving_local_body_and_arrow_placement() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    void Block<T, U>()
                        where T : class
                        where U : struct { }
                    T Expression<T>()
                        where T
                            : class,
                            new() =>
            new T()
              ;
                }
            }
            """
        );

    [Test]
    public Task Diagnostic_for_parent_only_section_violation_under_accessor_block() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C
            {
                int P
                {
                    get
                    {
                        void Local<T>()
            where T : class { }
                        return 0;
                    }
                }
            }↑
            """
        );

    [Test]
    public Task Fix_parent_only_single_clause_indentation_under_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T>()
                where T : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>()
                            where T : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_parent_only_section_under_accessor_block_is_discoverable_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int P
                    {
                        get
                        {
                            void Local<T>()
                where T : class { }
                            return 0;
                        }
                    }
                }↑
                """,
                """
                class C
                {
                    int P
                    {
                        get
                        {
                            void Local<T>()
                                where T : class { }
                            return 0;
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_more_than_two_clauses_expands_section_without_splitting_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U, V>() where T : class where U : struct where V : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U, V>()
                            where T : class
                            where U : struct
                            where V : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_authored_sibling_break_expands_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        T Local<T, U>() where T : class, new()
                where U : class => new T();
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        T Local<T, U>()
                            where T : class, new()
                            where U : class => new T();
                    }
                }
                """
            );

    [Test]
    public Task Fix_sibling_on_canonical_constraint_continuation_uses_shared_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where T
                                : class,
                                new() where U : class,
                new() { }
                    }
                }↑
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
                            where U
                                : class,
                                new() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_continued_name_sets_section_and_clause_baselines_without_reformatting_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        static void
                            Local<T, U>() where T : class,
                new() where U : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        static void
                            Local<T, U>()
                                where T
                                    : class,
                                    new()
                                where U : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_section_width_precedes_clause_and_list_expansion_and_stops_at_equality() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T>(int value) where T : class, new() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>(int value)
                            where T : class, new() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_parameter_fallback_precedes_type_parameters_and_reconciles_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>(int firstValue, int secondValue) where T : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>(
                            int firstValue,
                            int secondValue
                        )
                            where T : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_type_parameter_final_fallback_retains_parameter_chop_without_method_header_moves() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        static void Local<TFirstParameterName, TSecondParameterName>(int value) where TFirstParameterName : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        static void Local<
                            TFirstParameterName,
                            TSecondParameterName
                        >(
                            int value
                        )
                            where TFirstParameterName
                                : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_clause_width_one_beyond_limit_expands_only_after_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T>(int value) where T : class, new() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>(int value)
                            where T
                                : class,
                                new() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_section_width_stops_when_clause_line_is_one_below_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T>(int value) where T : class, new() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>(int value)
                            where T : class, new() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_whole_section_moves_even_when_only_rightmost_clause_movement_would_fit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>() where T : class where U : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where T : class
                            where U : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_rightmost_clause_expands_without_chopping_fitting_parameters_or_left_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>(T first, U second) where T : class where U : class, System.IDisposable, new() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>(T first, U second)
                            where T : class
                            where U
                                : class,
                                System.IDisposable,
                                new() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_clause_width_continues_left_when_both_section_lines_remain_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>(T first, U second) where T : class, System.IDisposable, new() where U : class, System.IDisposable, new() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>(T first, U second)
                            where T
                                : class,
                                System.IDisposable,
                                new()
                            where U
                                : class,
                                System.IDisposable,
                                new() { }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_clause_width_without_unrelated_parameter_or_header_breaks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        void Local<T>(int value)
                            where T
                                : System.IDisposable { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_empty_parameters_are_skipped_before_type_parameter_final_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        static void Local<TFirstParameterName, TSecondParameterName>() where TFirstParameterName : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        static void Local<
                            TFirstParameterName,
                            TSecondParameterName
                        >()
                            where TFirstParameterName
                                : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_authored_parameter_break_places_section_after_required_child_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>(T first,
                U second) where T : class where U : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>(
                            T first,
                            U second
                        )
                            where T : class
                            where U : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_detached_type_and_parameter_openers_keep_flat_header_baselines_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local
                            <T,
                U>
                            (T first,
                U second) where T : class where U : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local
                            <
                                T,
                                U
                            >
                            (
                                T first,
                                U second
                            )
                            where T : class
                            where U : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_constraint_descendant_closing_line_does_not_supply_sibling_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>() where T : System.Collections.Generic.IEnumerable<
                  int
                  > where U : class,
                new() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where T
                                : System.Collections.Generic.IEnumerable<
                  int
                  >
                            where U
                                : class,
                                new() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_clause_join_and_flat_direct_parts_use_settled_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>() where
                T
                :

                class,
                new() where U : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where
                                T
                                : class,
                                new()
                            where U : class { }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_after_final_fallback_with_unavoidably_overlong_name() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        static void LocalFunctionWithAnUnavoidablyLongName<
                            T
                        >()
                            where T : class { }
                    }
                }
                """
            );
}

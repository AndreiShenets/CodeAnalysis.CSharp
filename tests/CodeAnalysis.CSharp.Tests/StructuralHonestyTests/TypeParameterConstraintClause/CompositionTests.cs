using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class CompositionTests
{
    [Test]
    public Task Fix_completed_child_and_clause_edits_keep_adjacent_declaration_suffix_in_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C↓<T,
                U>↑ ↓where T : class, new()↑ { } class LongFollowingName { }
                """,
                """
                class C<
                    T,
                    U
                >
                    where T
                        : class,
                        new() { } class LongFollowingName { }
                """
            );

    [Test]
    public Task Fix_nested_host_retains_adjacent_declaration_suffix_after_child_replacement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class Outer
                {
                    class C↓<T,
                U>↑ ↓where T : class, new()↑ { } class LongFollowingName { }
                }
                """,
                """
                class Outer
                {
                    class C<
                        T,
                        U
                    >
                        where T
                            : class,
                            new() { } class LongFollowingName { }
                }
                """
            );

    [Test]
    public Task Fix_non_method_section_placement_avoids_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C<T, U>
                    ↓where T : class, new()↑ ↓where U : class, new()↑
                { }
                """,
                """
                class C<T, U>
                    where T : class, new()
                    where U : class, new()
                { }
                """
            );

    [Test]
    public Task Fix_completed_generic_list_expansion_reconciles_section_before_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C↓<TFirstParameterName, TSecondParameterName>↑ ↓where TFirstParameterName : class↑ { }
                """,
                """
                class C<
                    TFirstParameterName,
                    TSecondParameterName
                >
                    where TFirstParameterName : class { }
                """
            );

    [Test]
    public Task Fix_section_movement_satisfies_width_without_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T>() where T : class, System.IDisposable, new() { }↑
                }
                """,
                """
                class C
                {
                    void M<T>()
                        where T : class, System.IDisposable, new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_body_movement_satisfies_width_without_section_or_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T>() where T : class { }↑
                }
                """,
                """
                class C
                {
                    void M<T>() where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_clause_width_expansion_precedes_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T>(int first) where T : class, new() { }↑
                }
                """,
                """
                class C
                {
                    void M<T>(int first)
                        where T
                            : class,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_only_rightmost_overlong_clause_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T : class where U : class, new() { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T : class
                        where U
                            : class,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_continues_left_when_both_clauses_still_exceed_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T : class, new() where U : class, new() { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T
                            : class,
                            new()
                        where U
                            : class,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_required_clause_normalization_precedes_width_and_reconciles_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M<T>(int value) where T : class,
                new() { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M<T>(int value)
                        where T
                            : class,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_name_movement_recalculates_clause_continuations_but_not_arrow_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static T LongMethodName<T>() where T : class,
                new() => new T();↑
                }
                """,
                """
                class C
                {
                    public static T
                        LongMethodName<T>()
                            where T
                                : class,
                                new()
                        => new T();
                }
                """
            );

    [Test]
    public Task Fix_name_movement_preserves_first_header_token_block_and_semicolon_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract void LongMethodName<T>() where T : class,
                new()
                        ;↑

                    ↓public static void OtherMethodName<T>() where T : class,
                new() { }↑
                }
                """,
                """
                abstract class C
                {
                    public abstract void
                        LongMethodName<T>()
                            where T
                                : class,
                                new()
                    ;

                    public static void
                        OtherMethodName<T>()
                            where T
                                : class,
                                new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_clause_normalization_keeps_trailing_boundary_comment_with_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓T M<T>() where T : class,
                new() /* header
                 unchanged */ => new T();↑
                }
                """,
                """
                class C
                {
                    T M<T>()
                        where T
                            : class,
                            new() /* header
                 unchanged */
                        => new T();
                }
                """
            );

    [Test]
    public Task Fix_multiline_clause_requires_leading_guarded_arrow_and_expression_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓T M<T>() where T : class,
                new() => /* guard
                 exact */ new T();↑
                }
                """,
                """
                class C
                {
                    T M<T>()
                        where T
                            : class,
                            new()
                        => /* guard
                 exact */
                            new T();
                }
                """
            );

    [Test]
    public Task Fix_multiline_delegated_type_expands_section_without_reindenting_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T : System.Collections.Generic.IEnumerable<

                 U> where U : class { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T
                            : System.Collections.Generic.IEnumerable<

                 U>
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_unavoidable_constraint_line_without_unrelated_header_wrapping() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    void M<T>(int value)
                        where T
                            : System.IDisposable
                    { }
                }
                """
            );

    [Test]
    public Task Fix_body_movement_excludes_unrelated_overlong_expression_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓string M<T>() where T : class => "This body line remains longer than the configured width.";↑
                }
                """,
                """
                class C
                {
                    string M<T>() where T : class =>
                        "This body line remains longer than the configured width.";
                }
                """
            );

    [Test]
    public Task Fix_multiline_clause_expands_section_and_moves_arrow_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓T M<T, U>() where T : class,
                        new() where U : class => new T();↑
                }
                """,
                """
                class C
                {
                    T M<T, U>()
                        where T
                            : class,
                            new()
                        where U : class
                        => new T();
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class CompositionTests
{
    [Test]
    public Task Fix_clause_normalization_reconciles_attribute_separation_before_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓[System.Obsolete] void M<T>(int value) ↓where T : class,
                new()↑ { }↑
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
    public Task Fix_clause_normalization_preserves_header_comment_and_joins_moved_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓T M<T>() ↓where T : class,
                new()↑ /* header
                 unchanged */ ↓=>

                new T()↑;↑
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
    public Task Fix_clause_expansion_moves_guarded_arrow_without_changing_expression_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓T M<T>() ↓where T : class,
                new()↑ ↓=> /* guard
                 exact */ /* next */ new T()↑;↑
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
                 exact */ /* next */
                            new T();
                }
                """
            );

    [Test]
    public Task Fix_sibling_start_after_canonical_constraint_continuation_uses_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M<T, U>()
                        where T
                            : class,
                            new() ↓where U : class,
                new()↑
                    { }↑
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
    public Task No_diagnostic_for_unavoidable_constraint_width_without_unrelated_header_breaks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    void M<T>(int x)
                        where T
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_name_movement_preserves_standalone_semicolon_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓ASCA0001↓public abstract void LongMethodName<T>() ↓where T : class,
                new()↑

                        ;↑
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
                }
                """
            );

    [Test]
    public Task Fix_continues_left_when_both_clause_lines_remain_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M<T, U>(T first, U second) ↓where T : class, System.IDisposable, new()↑ ↓where U : class, System.IDisposable, new()↑ { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>(T first, U second)
                        where T
                            : class,
                            System.IDisposable,
                            new()
                        where U
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_section_movement_stops_at_fitting_inline_clause() =>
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
    public Task Fix_body_movement_stops_before_section_and_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T>() where T : class { }↑ // This body suffix remains unavoidably overlong.
                }
                """,
                """
                class C
                {
                    void M<T>() where T : class
                    { } // This body suffix remains unavoidably overlong.
                }
                """
            );

    [Test]
    public Task Fix_rechecks_inline_clause_width_after_name_changes_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public static void LongMethodName<T>() ↓where T : System.IDisposable↑ { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        LongMethodName<T>()
                            where T
                                : System.IDisposable
                    { }
                }
                """
            );

    [Test]
    public Task Fix_name_movement_recalculates_clause_but_not_arrow_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public static T LongMethodName<T>() ↓where T : class,
                new()↑ => new T();↑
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
    public Task Fix_expands_rightmost_clause_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M<T, U>(T first, U second) where T : class ↓where U : class, System.IDisposable, new()↑ { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>(T first, U second)
                        where T : class
                        where U
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_multiline_clause_places_section_before_sibling_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓T M<T, U>() ↓where T : class,
                        new()↑ ↓where U : class,
                new()↑ => new T();↑
                }
                """,
                """
                class C
                {
                    T M<T, U>()
                        where T
                            : class,
                            new()
                        where U
                            : class,
                            new()
                        => new T();
                }
                """
            );
}

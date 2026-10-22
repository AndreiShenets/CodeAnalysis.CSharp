using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordStructDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class WidthTests
{
    [Test]
    public Task No_diagnostic_for_full_line_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                record struct R<T>(T Value) where T : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                record struct R<T>(T Value) where T : class;
                """
            );

    [Test]
    public Task Fix_full_line_one_above_limit_moves_section_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(43)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>(T Value) where T : class;↑
                """,
                """
                record struct R<T>(T Value)
                    where T : class;
                """
            );

    [Test]
    public Task Fix_whole_section_even_when_moving_only_last_clause_would_suffice() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>(T Value) where T : class where U : class { }↑
                """,
                """
                record struct R<T, U>(T Value)
                    where T : class
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_continues_left_after_rightmost_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>(T Value) where T : class, System.IDisposable, new() where U : class, System.IDisposable, new();↑
                """,
                """
                record struct R<T, U>(T Value)
                    where T
                        : class,
                        System.IDisposable,
                        new()
                    where U
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task Fix_normalizes_section_indentation_before_width_without_expanding_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(27)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>
                            where T : class, new();↑
                """,
                """
                record struct R<T>
                    where T : class, new();
                """
            );

    [Test]
    public Task No_diagnostic_for_default_width_of_leading_and_nonleading_tabs_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                record struct R<T>
                	where T : class,	new();
                """
            );

    [Test]
    public Task Fix_custom_width_of_leading_and_nonleading_tabs_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(27)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>
                	where T : class,	new();↑
                """,
                """
                record struct R<T>
                	where T
                		: class,
                		new();
                """
            );

    [Test]
    public Task Fix_utf16_surrogate_pair_in_suffix_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(32)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>
                    where T : class, new(); // 😀↑
                """,
                """
                record struct R<T>
                    where T
                        : class,
                        new(); // 😀
                """
            );

    [Test]
    public Task Fix_full_line_body_and_comment_suffix_pressure_preserves_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(32)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T> where T : class { } /* suffix */↑
                """,
                """
                record struct R<T>
                    where T
                        : class { } /* suffix */
                """
            );

    [Test]
    public Task No_diagnostic_for_unavoidable_overlength_after_all_width_steps_are_exhausted() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                record struct R<
                    TParameterNameThatCannotBeShortened
                >(
                    TParameterNameThatCannotBeShortened Value
                )
                    where TParameterNameThatCannotBeShortened
                        : class;
                """
            );

    [Test]
    public Task Fix_skips_empty_positional_parameters_before_type_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<TFirstParameter, TSecondParameter>() where TFirstParameter : class;↑
                """,
                """
                record struct R<
                    TFirstParameter,
                    TSecondParameter
                >()
                    where TFirstParameter : class;
                """
            );

    [Test]
    public Task Fix_skips_absent_positional_parameters_before_type_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<TFirstParameter, TSecondParameter> where TFirstParameter : class;↑
                """,
                """
                record struct R<
                    TFirstParameter,
                    TSecondParameter
                >
                    where TFirstParameter : class;
                """
            );

    [Test]
    public Task Fix_required_colon_move_joins_constraint_before_list_width_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(29)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>(T Value) where T :
                            System.IDisposable;↑
                """,
                """
                record struct R<T>(T Value)
                    where T
                        : System.IDisposable;
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.InterfaceDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class WidthTests
{
    [Test]
    public Task Fix_root_separation_preserves_fitting_interface_with_overlong_exterior_declarations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class LongContainingTypeName { interface I<T> where T : class { } } class LongFollowingTypeName { }↑
                """,
                """
                class LongContainingTypeName { interface I<T> where T : class { } }
                class LongFollowingTypeName { }
                """
            );

    [Test]
    public Task Fix_section_normalization_ignores_following_declaration_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓interface I<T>
                where T : class { } class LongFollowingTypeName { }↑
                """,
                """
                interface I<T>
                    where T : class { }
                class LongFollowingTypeName { }
                """
            );

    [Test]
    public Task No_diagnostic_for_nested_tab_indented_header_at_custom_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                class Outer
                {
                	interface I<T> where T : class { }
                }
                """
            );

    [Test]
    public Task Fix_section_width_counts_nonleading_tab_at_custom_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓interface I<T>	where T : class { }↑
                """,
                """
                interface I<T>
                	where T : class { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                interface I<T> where T : class { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                interface I<T> where T : class { }
                """
            );

    [Test]
    public Task Fix_inline_section_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                ↓interface I<T> where T : class { }↑
                """,
                """
                interface I<T>
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_rightmost_clause_expands_before_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : class where U : class, System.IDisposable, new() { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new() { }
                """
            );

    [Test]
    public Task Fix_continues_left_to_other_overlong_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : class, System.IDisposable, new() where U : class, System.IDisposable, new() { }↑
                """,
                """
                interface I<T, U>
                    where T
                        : class,
                        System.IDisposable,
                        new()
                    where U
                        : class,
                        System.IDisposable,
                        new() { }
                """
            );

    [Test]
    public Task Fix_type_parameter_fallback_follows_settled_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓interface I<TFirstParameterName, TSecondParameterName> where TFirstParameterName : class { }↑
                """,
                """
                interface I<
                    TFirstParameterName,
                    TSecondParameterName
                >
                    where TFirstParameterName
                        : class { }
                """
            );

    [Test]
    public Task Fix_type_parameter_fallback_skips_absent_parameter_and_constraint_steps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓interface I<TFirstParameterName, TSecondParameterName> { }↑
                """,
                """
                interface I<
                    TFirstParameterName,
                    TSecondParameterName
                > { }
                """
            );

    [Test]
    public Task Fix_inherited_interface_suffix_keeps_type_parameters_inline_after_section_moves() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓interface I<T> : System.IDisposable where T : class { }↑
                """,
                """
                interface I<T> : System.IDisposable
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_corrects_indentation_before_clause_width_is_measured() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓interface I<T>
                                where T : class { }↑
                """,
                """
                interface I<T>
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_final_exterior_comment_contributes_width_without_being_rewritten() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓interface I<T> where T : class /* This explanation remains unavoidably overlong. */ { }↑
                """,
                """
                interface I<T>
                    where T
                        : class /* This explanation remains unavoidably overlong. */ { }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_constraint_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                interface I<T>
                    where T
                        : System.IDisposable
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_type_parameter_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                interface I<
                    AnUnavoidablyLongTypeParameter
                >
                    where AnUnavoidablyLongTypeParameter
                        : class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_overlong_unsupported_header_without_eligible_fallback() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                interface AnUnavoidablyLongInterfaceName : System.IDisposable { }
                """
            );
}

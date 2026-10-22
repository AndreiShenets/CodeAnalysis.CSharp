using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class WidthTests
{
    [Test]
    public Task No_diagnostic_for_inline_section_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                record C<T> where T : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                record C<T> where T : class;
                """
            );

    [Test]
    public Task Fix_inline_section_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                ↓record C<T> where T : class;↑
                """,
                """
                record C<T>
                    where T : class;
                """
            );

    [Test]
    public Task Fix_whole_section_even_when_moving_only_last_clause_would_suffice() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓record C<T, U> where T : class where U : class;↑
                """,
                """
                record C<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_rightmost_overlong_clause_after_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓record C<T, U> where T : class where U : class, System.IDisposable, new();↑
                """,
                """
                record C<T, U>
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task Fix_nonpositional_record_skips_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓record class C<TFirstParameterName, TSecondParameterName> where TFirstParameterName : class;↑
                """,
                """
                record class C<
                    TFirstParameterName,
                    TSecondParameterName
                >
                    where TFirstParameterName : class;
                """
            );

    [Test]
    public Task Fix_parameter_chopping_then_type_parameter_splitting_when_still_needed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓record class C<TFirstParameterName, TSecondParameterName>(int first, int second) where TFirstParameterName : class;↑
                """,
                """
                record class C<
                    TFirstParameterName,
                    TSecondParameterName
                >(
                    int first,
                    int second
                )
                    where TFirstParameterName : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_width_fallbacks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                record C<
                    VeryLongTypeParameterName
                >(
                    VeryLongTypeParameterName Value
                )
                    where VeryLongTypeParameterName
                        : System.Collections.Generic.IEnumerable<int>;
                """
            );

    [Test]
    public Task Fix_empty_positional_list_skips_to_type_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓record class C<TFirstParameterName, TSecondParameterName>();↑
                """,
                """
                record class C<
                    TFirstParameterName,
                    TSecondParameterName
                >();
                """
            );

    [Test]
    public Task Fix_positional_parameters_precede_type_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓record C<TFirstName, TSecondName>(int first, int second) where TFirstName : class;↑
                """,
                """
                record C<TFirstName, TSecondName>(
                    int first,
                    int second
                )
                    where TFirstName : class;
                """
            );

    [Test]
    public Task Fix_section_placement_satisfies_width_before_child_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓record C<T>() where T : class, System.IDisposable, new();↑
                """,
                """
                record C<T>()
                    where T : class, System.IDisposable, new();
                """
            );
}

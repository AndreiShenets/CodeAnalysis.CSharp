using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterList;

public class CompositionTests
{
    [Test]
    public Task Fix_attribute_descendant_and_list_closer_preserve_canonical_attribute_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<
                    [
                        A(nameof(/* name
                  exact */ System.String))
                    ]
                    T> { }↑
                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                struct S<
                    [
                        A(nameof(/* name
                  exact */
                            System.String
                        ))
                    ]
                    T
                > { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_normalizes_moved_name_and_detached_list_without_accumulating_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static
                void
                M
                <T,
                U>(
                int first,
                int second
                ) where T : class { }↑
                }
                """,
                """
                class C
                {
                    public static
                        void
                        M
                        <
                            T,
                            U
                        >(
                            int first,
                            int second
                        )
                            where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_single_entry_final_fallback_preserves_unavoidable_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓void MethodWithAnUnavoidableLongName<T>() { }↑
                }
                """,
                """
                class C
                {
                    void
                        MethodWithAnUnavoidableLongName<
                            T
                        >()
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_final_fallback() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    void
                        MethodWithAnUnavoidableLongName<
                            T
                        >()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_expression_movement_removes_suffix_width_without_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓int M<T, U>() => 0;↑ // This explanation exceeds the configured line length.
                }
                """,
                """
                class C
                {
                    int M<T, U>() =>
                        0; // This explanation exceeds the configured line length.
                }
                """
            );

    [Test]
    public Task Fix_body_movement_removes_comment_width_without_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() { }↑ // This explanation exceeds the configured line length.
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                    { } // This explanation exceeds the configured line length.
                }
                """
            );

    [Test]
    public Task Fix_constraint_movement_stops_before_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T : class where U : class { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_parameter_chopping_stops_before_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>(T firstParameter, U secondParameter) { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>(
                        T firstParameter,
                        U secondParameter
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_name_movement_stops_before_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void CreateValue<T, U>() { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        CreateValue<T, U>()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_return_type_movement_preserves_short_generic_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Int32 M<T, U>() => 0;↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Int32
                        M<T, U>() =>
                        0;
                }
                """
            );

    [Test]
    public Task Fix_normalizes_multiline_list_before_width_and_reconciles_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M<T, U,
                V>() where T : class => System.Console.WriteLine(0);↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M<
                        T,
                        U,
                        V
                    >()
                        where T : class
                        => System.Console.WriteLine(0);
                }
                """
            );

    [Test]
    public Task Fix_expansion_reconciles_attributes_and_following_list_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public static void M<TFirstParameterName, TSecondParameterName>(int first, int second) { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public static void
                        M<
                            TFirstParameterName,
                            TSecondParameterName
                        >(
                            int first,
                            int second
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_final_fallback_preserves_return_and_name_breaks_in_bodyless_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract System.Int32 M<TFirstParameterName, TSecondParameterName>();↑
                }
                """,
                """
                abstract class C
                {
                    public abstract
                        System.Int32
                        M<
                            TFirstParameterName,
                            TSecondParameterName
                        >();
                }
                """
            );

    [Test]
    public Task Fix_splits_type_parameters_only_after_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<TFirstParameterName, TSecondParameterName>() { }↑
                }
                """,
                """
                class C
                {
                    void
                        M<
                            TFirstParameterName,
                            TSecondParameterName
                        >()
                    { }
                }
                """
            );
}

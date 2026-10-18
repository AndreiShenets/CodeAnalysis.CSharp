using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class CompositionTests
{
    [Test]
    public Task Fix_return_movement_preserves_net_zero_comment_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public static System.Collections.Generic.Dictionary<
                            /* first
                zero
                            last */ int, string> M() => null;
                }↑
                """,
                """
                class C
                {
                    public static
                        System.Collections.Generic.Dictionary<
                            /* first
                zero
                            last */
                            int,
                            string
                        > M() =>
                        null;
                }
                """
            );

    [Test]
    public Task Fix_return_movement_preserves_net_zero_opener_comment_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public static System.Collections.Generic.Dictionary
                            /* first
                zero
                            last */ <int, string> M() => null;
                }↑
                """,
                """
                class C
                {
                    public static
                        System.Collections.Generic.Dictionary
                            /* first
                zero
                            last */
                            <int, string> M() =>
                        null;
                }
                """
            );

    [Test]
    public Task Fix_parameter_placement_precedes_saturating_comment_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(System.Tuple<
                            /* first
                zero
                            last */ int> value) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        System.Tuple<
                            /* first
                zero
                            last */
                            int
                        > value
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_join_remeasures_local_type_suffix_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        System.Tuple
                            <int, string> descriptiveLocalName = null;
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Tuple<
                            int,
                            string
                        > descriptiveLocalName = null;
                    }
                }
                """
            );

    [Test]
    public Task Fix_join_remeasures_property_suffix_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple
                        <int, string> VeryDescriptivePropertyName => null;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        string
                    > VeryDescriptivePropertyName => null;
                }
                """
            );

    [Test]
    public Task Fix_nested_name_join_removes_outer_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<System.Tuple
                        <int>> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<System.Tuple<int>> value;
                }
                """
            );

    [Test]
    public Task Fix_class_type_parameter_width_precedes_supplied_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<TFirstParameter, TSecondParameter> : System.Collections.Generic.List<int> { }↑
                """,
                """
                class C<
                    TFirstParameter,
                    TSecondParameter
                > : System.Collections.Generic.List<int> { }
                """
            );

    [Test]
    public Task Fix_join_remeasures_actual_invocation_prefix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        System.Linq.Enumerable.Repeat
                            <string>("value", 10);
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Linq.Enumerable.Repeat<
                            string
                        >(
                            "value",
                            10
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_outer_normalization_recalculates_nested_protected_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<System.Tuple // nested
                <int>> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        System.Tuple // nested
                            <int>
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_outer_expansion_then_remaining_nested_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int, System.Tuple<string, long>> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        System.Tuple<
                            string,
                            long
                        >
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_join_before_method_shape_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract System.Tuple
                        <int> M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract System.Tuple<int> M();
                }
                """
            );

    [Test]
    public Task Fix_join_remeasures_actual_full_field_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple
                        <int, string> descriptiveFieldName;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        string
                    > descriptiveFieldName;
                }
                """
            );

    [Test]
    public Task Fix_protected_opener_below_continued_return() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                        System.Tuple // result type
                <int> M()
                    { return null; }
                }↑
                """,
                """
                class C
                {
                    public
                        System.Tuple // result type
                            <int> M()
                    {
                        return null;
                    }
                }
                """
            );

    [Test]
    public Task Fix_creation_value_arguments_before_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    object value = new System.Tuple<int, int>(1234, 5678);
                }↑
                """,
                """
                class C
                {
                    object value = new System.Tuple<
                        int,
                        int
                    >(
                        1234,
                        5678
                    );
                }
                """
            );

    [Test]
    public Task Fix_primary_base_value_arguments_before_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B<T>(int first, int second) { }
                class C(int value)
                    : B<string>(value, value) { } // suffix↑
                """,
                """
                class B<T>(int first, int second) { }
                class C(int value)
                    : B<string>(
                        value,
                        value
                    ) { } // suffix
                """
            );

    [Test]
    public Task Fix_invocation_value_arguments_before_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System.Linq;

                class C
                {
                    void M()
                    {
                        Enumerable.Repeat<string>("value", 10);
                    }
                }↑
                """,
                """
                using System.Linq;

                class C
                {
                    void M()
                    {
                        Enumerable.Repeat<string>(
                            "value",
                            10
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_method_return_movement_precedes_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public static System.Tuple<int, string> M() => null;
                }↑
                """,
                """
                class C
                {
                    public static
                        System.Tuple<int, string>
                        M() =>
                        null;
                }
                """
            );

    [Test]
    public Task Fix_outer_width_before_nested_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System;
                using System.Collections.Generic;

                class C
                {
                    Dictionary<int, Tuple<string, long>> value;
                }↑
                """,
                """
                using System;
                using System.Collections.Generic;

                class C
                {
                    Dictionary<
                        int,
                        Tuple<string, long>
                    > value;
                }
                """
            );
}

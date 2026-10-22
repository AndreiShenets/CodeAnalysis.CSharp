using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class CompositionTests
{
    [Test]
    public Task Fix_qualified_type_width_uses_updated_left_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class ContainerWithLongName<T>
                {
                    public class Inner<U> { }
                }

                class C
                {
                    ContainerWithLongName<int>.Inner<string> value;
                }↑
                """,
                """
                class ContainerWithLongName<T>
                {
                    public class Inner<U> { }
                }

                class C
                {
                    ContainerWithLongName<
                        int
                    >.Inner<string> value;
                }
                """
            );

    [Test]
    public Task Fix_foreach_body_before_supplied_expression_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(75)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        foreach (var value in System.Array.Empty<System.Tuple<int>>()) { System.Console.WriteLine(value); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        foreach (var value in System.Array.Empty<System.Tuple<int>>()) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_fixed_body_before_supplied_pointer_type_width()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithMaxLineLength(60)
                .WithFixIterations();

        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectCompilationOptions(
                    projectId,
                    ((CSharpCompilationOptions)solution.GetProject(projectId)!.CompilationOptions!).WithAllowUnsafe(true)
                )
        );

        return test.VerifyAsync(
            """
            ↓struct Cell<T> where T : unmanaged { }
            unsafe class C
            {
                void M(Cell<int>[] values)
                {
                    fixed (Cell<int>* pointer = values) { System.Console.WriteLine(0); }
                }
            }↑
            """,
            """
            struct Cell<T> where T : unmanaged { }
            unsafe class C
            {
                void M(Cell<int>[] values)
                {
                    fixed (Cell<int>* pointer = values) {
                        System.Console.WriteLine(0);
                    }
                }
            }
            """
        );
    }

    [Test]
    public Task Fix_deconstructing_foreach_body_before_supplied_variable_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(70)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M((System.Tuple<int>, int)[] values)
                    {
                        foreach ((System.Tuple<int> x, int y) in values) { System.Console.WriteLine(x); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M((System.Tuple<int>, int)[] values)
                    {
                        foreach ((System.Tuple<int> x, int y) in values) {
                            System.Console.WriteLine(x);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_while_body_before_supplied_pattern_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(object value)
                    {
                        while (value is System.Tuple<int>) { System.Console.WriteLine(value); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M(object value)
                    {
                        while (value is System.Tuple<int>) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_using_body_before_supplied_resource_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(65)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        using (System.Threading.ThreadLocal<int> value = null) { System.Console.WriteLine(value); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        using (System.Threading.ThreadLocal<int> value = null) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_lock_body_before_supplied_expression_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        lock (typeof(System.Tuple<int>)) { System.Console.WriteLine(0); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        lock (typeof(System.Tuple<int>)) {
                            System.Console.WriteLine(0);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_explicit_property_accessor_before_supplied_interface_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T>
                {
                    int P { get; }
                }
                class C : I<System.Int32>
                {
                    int I<System.Int32>.P { get { return 0; } }
                }↑
                """,
                """
                interface I<T>
                {
                    int P { get; }
                }
                class C : I<System.Int32>
                {
                    int I<System.Int32>.P { get {
                        return 0;
                    } }
                }
                """
            );

    [Test]
    public Task Fix_explicit_event_accessors_before_supplied_interface_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T>
                {
                    event System.Action E;
                }
                class C : I<System.Int32>
                {
                    event System.Action I<System.Int32>.E { add { return; } remove { return; } }
                }↑
                """,
                """
                interface I<T>
                {
                    event System.Action E;
                }
                class C : I<System.Int32>
                {
                    event System.Action I<System.Int32>.E { add {
                        return;
                    } remove {
                        return;
                    } }
                }
                """
            );

    [Test]
    public Task Fix_for_body_before_supplied_header_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(65)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        for (System.Tuple<int> x = null; x != null;) { System.Console.WriteLine(x); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        for (System.Tuple<int> x = null; x != null;) {
                            System.Console.WriteLine(x);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_catch_body_before_supplied_header_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class E<T> : System.Exception { }
                class C
                {
                    void M()
                    {
                        try { }
                        catch (E<System.Int32> error) { System.Console.WriteLine(error); }
                    }
                }↑
                """,
                """
                class E<T> : System.Exception { }
                class C
                {
                    void M()
                    {
                        try { }
                        catch (E<System.Int32> error) {
                            System.Console.WriteLine(error);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_if_body_before_supplied_pattern_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(object value)
                    {
                        if (value is System.Tuple<int>) { System.Console.WriteLine(value); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M(object value)
                    {
                        if (value is System.Tuple<int>) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_foreach_body_before_supplied_header_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(System.Tuple<int>[] values)
                    {
                        foreach (System.Tuple<int> value in values) { System.Console.WriteLine(value); }
                    }
                }↑
                """,
                """
                class C
                {
                    void M(System.Tuple<int>[] values)
                    {
                        foreach (System.Tuple<int> value in values) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_explicit_lambda_body_before_supplied_return_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate System.Tuple<int> D();
                    D factory = System.Tuple<int> () => { return null; };
                }↑
                """,
                """
                class C
                {
                    delegate System.Tuple<int> D();
                    D factory = System.Tuple<int> () => {
                        return null;
                    };
                }
                """
            );

    [Test]
    public Task Fix_event_accessor_bodies_before_supplied_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    event System.Action<int> E { add { return; } remove { return; } }
                }↑
                """,
                """
                class C
                {
                    event System.Action<int> E { add {
                        return;
                    } remove {
                        return;
                    } }
                }
                """
            );

    [Test]
    public Task Fix_indexer_accessor_body_before_supplied_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int> this[int i] { get { return null; } }
                }↑
                """,
                """
                class C
                {
                    System.Tuple<int> this[int i] { get {
                        return null;
                    } }
                }
                """
            );

    [Test]
    public Task Fix_operator_parameters_and_body_before_supplied_return_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public static System.Tuple<int> operator +(C l, C r) { return null; }
                }↑
                """,
                """
                class C
                {
                    public static System.Tuple<int> operator +(
                        C l,
                        C r
                    ) {
                        return null;
                    }
                }
                """
            );

    [Test]
    public Task Fix_delegate_parameter_width_before_supplied_return_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate System.Tuple<int> D(int first, int second);↑
                """,
                """
                delegate System.Tuple<int> D(
                    int first,
                    int second
                );
                """
            );

    [Test]
    public Task Fix_local_function_parameter_width_before_supplied_return_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        System.Tuple<int> Local(int first, int second) { return null; }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Tuple<int> Local(
                            int first,
                            int second
                        ) {
                            return null;
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_declaration_and_member_have_independent_type_width_sequences() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<TFirstParameter, TSecondParameter> : System.Collections.Generic.List<int>
                {
                    System.Collections.Generic.Dictionary<int, string> descriptiveFieldName;
                }↑
                """,
                """
                class C<
                    TFirstParameter,
                    TSecondParameter
                > : System.Collections.Generic.List<int>
                {
                    System.Collections.Generic.Dictionary<
                        int,
                        string
                    > descriptiveFieldName;
                }
                """
            );

    [Test]
    public Task Fix_parameter_width_precedes_supplied_parameter_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(65)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(System.Collections.Generic.Dictionary<int, string> value) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        System.Collections.Generic.Dictionary<int, string> value
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_default_value_argument_width_precedes_supplied_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(58)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(string value = nameof(System.Tuple<int, string>)) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        string value = nameof(
                            System.Tuple<int, string>
                        )
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_interface_type_parameter_width_precedes_supplied_base_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<TFirstParameter, TSecondParameter> : System.Collections.Generic.IEnumerable<int> { }↑
                """,
                """
                interface I<
                    TFirstParameter,
                    TSecondParameter
                > : System.Collections.Generic.IEnumerable<int> { }
                """
            );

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

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class HostTests
{
    [Test]
    public Task No_diagnostic_for_compact_base_and_primary_base_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T> { }
            class B<T>(T value) { }
            class C(int value) : B<int>(value), I<string> { }
            struct S : I<int> { }
            interface J : I<int> { }
            record R : I<int>;
            record struct V : I<int>;
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_return_type_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                delegate System.Tuple<int, string> D();

                System.Tuple<int, string> M()
                {
                    System.Tuple<int, string> Local() => null;
                    D factory = System.Tuple<int, string> () => null;
                    return Local();
                }
            }
            """
        );

    [Test]
    public Task Fix_field_local_property_indexer_and_event_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int,
                string> field;
                    event System.Action<int,
                string> Changed;
                    System.Tuple<int,
                string> Property => null;
                    System.Tuple<int,
                string> this[int index] => null;

                    void M()
                    {
                        System.Tuple<int,
                string> local = null;
                    }
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        string
                    > field;
                    event System.Action<
                        int,
                        string
                    > Changed;
                    System.Tuple<
                        int,
                        string
                    > Property => null;
                    System.Tuple<
                        int,
                        string
                    > this[int index] => null;

                    void M()
                    {
                        System.Tuple<
                            int,
                            string
                        > local = null;
                    }
                }
                """
            );

    [Test]
    public Task Fix_local_function_delegate_and_explicit_lambda_return_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate System.Tuple<int,
                string> D();

                    void M()
                    {
                        System.Tuple<int,
                string> Local() => null;
                        D factory = System.Tuple<int,
                string> () => null;
                    }
                }↑
                """,
                """
                class C
                {
                    delegate System.Tuple<
                        int,
                        string
                    > D();

                    void M()
                    {
                        System.Tuple<
                            int,
                            string
                        > Local() => null;
                        D factory = System.Tuple<
                            int,
                            string
                        > () => null;
                    }
                }
                """
            );

    [Test]
    public Task Fix_parameter_and_extension_receiver_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    static void M(
                        this System.Collections.Generic.IDictionary<int,
                string> values,
                        System.Tuple<int,
                string> other
                    )
                    { }
                }↑
                """,
                """
                static class Extensions
                {
                    static void M(
                        this System.Collections.Generic.IDictionary<
                            int,
                            string
                        > values,
                        System.Tuple<
                            int,
                            string
                        > other
                    )
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_compact_constraints_and_explicit_interface_names() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T>
            {
                void M();
            }
            class C<T> : I<int>
                where T : System.Collections.Generic.IEnumerable<int>
            {
                void I<int>.M() { }
            }
            """
        );

    [Test]
    public Task Fix_attachment_through_constraint_and_explicit_interface_owners() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T>
                {
                    void M();
                }
                class C<T> : I<int>
                    where T
                        : System.Collections.Generic.IEnumerable
                <int>
                {
                    void I
                <int>.M() { }
                }↑
                """,
                """
                interface I<T>
                {
                    void M();
                }
                class C<T> : I<int>
                    where T
                        : System.Collections.Generic.IEnumerable<int>
                {
                    void I<int>.M() { }
                }
                """
            );

    [Test]
    public Task Fix_invocation_method_group_and_conditional_access_names() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void N<T, U>() { }

                    void M(C other)
                    {
                        N<int,
                string>();
                        System.Action action = N<int,
                string>;
                        other?.N<int,
                string>();
                    }
                }↑
                """,
                """
                class C
                {
                    void N<T, U>() { }

                    void M(C other)
                    {
                        N<
                            int,
                            string
                        >();
                        System.Action action = N<
                            int,
                            string
                        >;
                        other?.N<
                            int,
                            string
                        >();
                    }
                }
                """
            );

    [Test]
    public Task Fix_object_and_array_creation_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        var value = new System.Collections.Generic.Dictionary<int,
                string>();
                        var values = new System.Tuple<int,
                string>[1];
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        var value = new System.Collections.Generic.Dictionary<
                            int,
                            string
                        >();
                        var values = new System.Tuple<
                            int,
                            string
                        >[1];
                    }
                }
                """
            );

    [Test]
    public Task Fix_cast_type_operation_and_pattern_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(object value)
                    {
                        var cast = (System.Tuple<int,
                string>)value;
                        var safe = value as System.Tuple<int,
                string>;
                        var type = typeof(System.Tuple<int,
                string>);
                        var empty = default(System.Tuple<int,
                string>);
                        bool matches = value is System.Tuple<int,
                string> item;
                    }
                }↑
                """,
                """
                class C
                {
                    void M(object value)
                    {
                        var cast = (System.Tuple<
                            int,
                            string
                        >)value;
                        var safe = value as System.Tuple<
                            int,
                            string
                        >;
                        var type = typeof(System.Tuple<
                            int,
                            string
                        >);
                        var empty = default(System.Tuple<
                            int,
                            string
                        >);
                        bool matches = value is System.Tuple<
                            int,
                            string
                        > item;
                    }
                }
                """
            );
    [Test]
    public Task Fix_loop_and_query_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System.Linq;

                class C
                {
                    void M(System.Collections.Generic.IEnumerable<System.Tuple<int, string>> values)
                    {
                        foreach (System.Tuple<int,
                string> item in values) { }
                        for (System.Tuple<int,
                string> item = null; false;) { }
                        var query = from System.Tuple<int,
                string> item in values select item;
                    }
                }↑
                """,
                """
                using System.Linq;

                class C
                {
                    void M(System.Collections.Generic.IEnumerable<System.Tuple<int, string>> values)
                    {
                        foreach (System.Tuple<
                            int,
                            string
                        > item in values) { }
                        for (System.Tuple<
                            int,
                            string
                        > item = null; false;) { }
                        var query = from System.Tuple<
                            int,
                            string
                        > item in values select item;
                    }
                }
                """
            );

    [Test]
    public Task Fix_catch_type_uses_the_catch_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class E<T> : System.Exception { }
                class C
                {
                    void M()
                    {
                        try { }
                        catch (E<int
                > error) { }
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
                        catch (E<
                            int
                        > error) { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_declaration_expression_type_inside_established_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    static void Get(out System.Tuple<int, string> value) => value = null;

                    void M()
                    {
                        Get(
                            out System.Tuple<int,
                string> result
                        );
                    }
                }↑
                """,
                """
                class C
                {
                    static void Get(out System.Tuple<int, string> value) => value = null;

                    void M()
                    {
                        Get(
                            out System.Tuple<
                                int,
                                string
                            > result
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_generic_attribute_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class AAttribute<T, U> : System.Attribute { }

                [A<int,
                string>]
                class C { }↑
                """,
                """
                class AAttribute<T, U> : System.Attribute { }

                [
                    A<
                        int,
                        string
                    >
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_qualified_nested_name_and_array_wrappers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class Outer<T>
                {
                    public class Inner<U> { }
                }
                class C
                {
                    global::Outer<int>.Inner<string
                >[] nested;
                    global::System.Tuple<System.Tuple<int,
                string>[]>[] values;
                }↑
                """,
                """
                class Outer<T>
                {
                    public class Inner<U> { }
                }
                class C
                {
                    global::Outer<int>.Inner<
                        string
                    >[] nested;
                    global::System.Tuple<
                        System.Tuple<
                            int,
                            string
                        >[]
                    >[] values;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_nullable_tuple_and_ref_wrappers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.List<int?>[] values;
                (System.Tuple<int, string> left, System.Tuple<long> right) pair;

                ref readonly System.Tuple<int, string> M() => throw new System.Exception();
            }
            """
        );

    [Test]
    public Task Fix_stack_allocation_pointer_and_function_pointer_type_wrappers()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
                Cell<int
            >* pointer;
                delegate*<Cell<int
            >, void> callback;

                void M()
                {
                    Cell<int>* values = stackalloc Cell<int
            >[1];
                }
            }↑
            """,
            """
            struct Cell<T> where T : unmanaged { }
            unsafe class C
            {
                Cell<
                    int
                >* pointer;
                delegate*<Cell<
                    int
                >, void> callback;

                void M()
                {
                    Cell<int>* values = stackalloc Cell<
                        int
                    >[1];
                }
            }
            """
        );
    }
}

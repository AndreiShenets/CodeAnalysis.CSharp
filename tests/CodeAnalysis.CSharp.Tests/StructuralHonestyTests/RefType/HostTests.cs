using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

public class HostTests
{
    [Test]
    public Task Fix_body_bearing_methods_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ref
                int M()
                    {
                        throw new System.Exception();
                    }↑

                    ↓public ref
                readonly
                int N()
                    {
                        throw new System.Exception();
                    }↑
                }
                """,
                """
                class C
                {
                    ref
                        int M()
                    {
                        throw new System.Exception();
                    }

                    public ref
                        readonly
                        int N()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_semicolon_only_method_headers_compose_with_ref_type_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                abstract class C
                {
                  ↓public

                 abstract ref
                int

                 M()
                  ;↑

                  ↓public abstract

                 ref
                readonly
                int

                 N()
                  ;↑
                }
                """,
                """
                abstract class C
                {
                    public
                        abstract ref
                        int
                        M()
                    ;

                    public abstract
                        ref
                        readonly
                        int
                        N()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_local_function_returns_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        ref
                int Local() => throw new System.Exception();
                        static ref
                readonly
                int ReadOnly() => throw new System.Exception();
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        ref
                            int Local() => throw new System.Exception();
                        static ref
                            readonly
                            int ReadOnly() => throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_delegate_returns_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    delegate ↓ref
                int↑ D();
                    delegate ↓ref
                readonly
                int↑ E();
                }
                """,
                """
                class C
                {
                    delegate ref
                        int D();
                    delegate ref
                        readonly
                        int E();
                }
                """
            );

    [Test]
    public Task Fix_property_types_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public ↓ref
                int↑ P => throw new System.Exception();
                    public ↓ref
                readonly
                int↑ Q => throw new System.Exception();
                }
                """,
                """
                class C
                {
                    public ref
                        int P => throw new System.Exception();
                    public ref
                        readonly
                        int Q => throw new System.Exception();
                }
                """
            );

    [Test]
    public Task Fix_indexer_types_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public ↓ref
                int↑ this[int index] => throw new System.Exception();
                    public ↓ref
                readonly
                int↑ this[string index] => throw new System.Exception();
                }
                """,
                """
                class C
                {
                    public ref
                        int this[int index] => throw new System.Exception();
                    public ref
                        readonly
                        int this[string index] => throw new System.Exception();
                }
                """
            );

    [Test]
    public Task Fix_explicit_lambda_returns_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate ref int D();
                delegate ref readonly int E();
                class C
                {
                    static int value;
                    ↓void M()
                    {
                        D first = ref
                int () => ref value;
                        E second = ref
                readonly
                int () => ref value;
                    }↑
                }
                """,
                """
                delegate ref int D();
                delegate ref readonly int E();
                class C
                {
                    static int value;
                    void M()
                    {
                        D first = ref
                            int () => ref value;
                        E second = ref
                            readonly
                            int () => ref value;
                    }
                }
                """
            );

    [Test]
    public Task Fix_ref_fields_in_both_forms()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net80;

        return test.VerifyAsync(
            """
            ref struct C
            {
                public ↓ref
            int↑ first;
                public ↓ref
            readonly
            int↑ second;
            }
            """,
            """
            ref struct C
            {
                public ref
                    int first;
                public ref
                    readonly
                    int second;
            }
            """
        );
    }

    [Test]
    public Task Fix_ref_locals_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        int value = 0;
                        ref
                int first = ref value;
                        ref
                readonly
                int second = ref value;
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        ref
                            int first = ref value;
                        ref
                            readonly
                            int second = ref value;
                    }
                }
                """
            );

    [Test]
    public Task Fix_for_initializer_types_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        int value = 0;
                        for (ref
                int first = ref value; false;) { }
                        for (ref
                readonly
                int second = ref value; false;) { }
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        for (ref
                            int first = ref value; false;) { }
                        for (ref
                            readonly
                            int second = ref value; false;) { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_foreach_types_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M(Values values)
                    {
                        foreach (ref
                int first in values) { }
                        foreach (ref
                readonly
                int second in values) { }
                    }↑
                }
                struct Values
                {
                    public Enumerator GetEnumerator() => default;
                }
                struct Enumerator
                {
                    public ref int Current => throw new System.Exception();
                    public bool MoveNext() => false;
                }
                """,
                """
                class C
                {
                    void M(Values values)
                    {
                        foreach (ref
                            int first in values) { }
                        foreach (ref
                            readonly
                            int second in values) { }
                    }
                }
                struct Values
                {
                    public Enumerator GetEnumerator() => default;
                }
                struct Enumerator
                {
                    public ref int Current => throw new System.Exception();
                    public bool MoveNext() => false;
                }
                """
            );

    [Test]
    public Task Fix_scoped_locals_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        int value = 0;
                        scoped ref
                int first = ref value;
                        scoped
                            ref
                readonly
                int second = ref value;
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        scoped ref
                            int first = ref value;
                        scoped
                            ref
                            readonly
                            int second = ref value;
                    }
                }
                """
            );

    [Test]
    public Task Fix_top_level_scoped_locals_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .VerifyAsync(
                """
                int value = 0;
                scoped ↓ref
                int↑ first = ref value;
                scoped
                    ↓ref
                readonly
                int↑ second = ref value;
                """,
                """
                int value = 0;
                scoped ref
                    int first = ref value;
                scoped
                    ref
                    readonly
                    int second = ref value;
                """
            );

    [Test]
    public Task Fix_top_level_local_functions_in_both_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static ref
                int Local() => throw new System.Exception();↑
                ↓static ref
                readonly
                int ReadOnly() => throw new System.Exception();↑
                """,
                """
                static ref
                    int Local() => throw new System.Exception();
                static ref
                    readonly
                    int ReadOnly() => throw new System.Exception();
                """
            );

    [Test]
    public Task Fix_nested_hosts_without_accumulating_header_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N
                {
                    class Outer
                    {
                        class Inner
                        {
                            ↓public
                                static
                                ref
                readonly
                int M()
                            {
                                ref
                int Local() => throw new System.Exception();
                                static
                                    ref
                readonly
                int ReadOnly() => throw new System.Exception();
                                throw new System.Exception();
                            }↑
                        }
                    }
                }
                """,
                """
                namespace N
                {
                    class Outer
                    {
                        class Inner
                        {
                            public
                                static
                                ref
                                readonly
                                int M()
                            {
                                ref
                                    int Local() => throw new System.Exception();
                                static
                                    ref
                                    readonly
                                    int ReadOnly() => throw new System.Exception();
                                throw new System.Exception();
                            }
                        }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_ref_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref  int D();
            """
        );

    [Test]
    public Task No_diagnostic_for_separated_ref_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref
                int D();
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_ref_readonly_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref  readonly int D();
            """
        );

    [Test]
    public Task No_diagnostic_for_only_ref_readonly_boundary_separated() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref
                readonly  int D();
            """
        );

    [Test]
    public Task No_diagnostic_for_only_readonly_type_boundary_separated() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref readonly
                int D();
            """
        );

    [Test]
    public Task No_diagnostic_for_both_ref_readonly_boundaries_separated() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref
                readonly
                int D();
            """
        );

    [Test]
    public Task Fix_unsupported_delegate_exterior_remains_exact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                  /* before */ public

                 delegate
                   ↓ref

                readonly

                int↑

                 D()
                  /* exterior
                 unchanged */ ;
                }
                """,
                """
                class C
                {
                  /* before */ public

                 delegate
                   ref
                        readonly
                        int

                 D()
                  /* exterior
                 unchanged */ ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_unsupported_parent_exterior_with_accepted_internal_parts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
              public

             ref
                    readonly
                    int

             P
                =>

            throw new System.Exception();
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_ref_parameter_expression_and_struct_modifiers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ref
            struct R { }
            class C
            {
                static int value;
                void M(
                    ref
            int first,
                    ref readonly
            int second
                )
                { }

                ref int N() =>
                    ref
            value;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_function_pointer_ref_modifiers()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();
        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectCompilationOptions(
                    projectId,
                    ((CSharpCompilationOptions)solution.GetProject(projectId)!.CompilationOptions!).WithAllowUnsafe(true)
                )
        );

        return test.VerifyAsync(
            """
            unsafe class C
            {
                delegate*<ref
            int, ref readonly
            int> pointer;
            }
            """
        );
    }
}

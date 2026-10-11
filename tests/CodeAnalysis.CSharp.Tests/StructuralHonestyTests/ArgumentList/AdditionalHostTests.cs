using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ArgumentList;

public class AdditionalHostTests
{
    [Test]
    public Task Fix_implicit_creation_preserves_standalone_comma_and_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int, int> value = new↓( // opener
                1
                /* separator */
                , 2
                // closer
                 )↑ /* exterior */;
                }
                """,
                """
                class C
                {
                    System.Tuple<int, int> value = new( // opener
                        1
                        /* separator */
                        ,
                        2
                    // closer
                    ) /* exterior */;
                }
                """
            );

    [Test]
    public Task Fix_implicit_creation_preserves_detached_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int> value = new
                        ↓(
                1)↑;
                }
                """,
                """
                class C
                {
                    System.Tuple<int> value = new
                        (
                            1
                        );
                }
                """
            );

    [Test]
    public Task Fix_primary_base_preserves_header_and_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B(int first, int second) { }
                class C(int value) : B↓(
                value
                , value)↑ /* exterior */ { }
                """,
                """
                class B(int first, int second) { }
                class C(int value) : B(
                    value
                    ,
                    value
                ) /* exterior */ { }
                """
            );

    [Test]
    public Task Fix_primary_base_list_inherits_continued_type_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B(int value) { }
                class C(int value) :
                    B↓(
                value)↑ { }
                """,
                """
                class B(int value) { }
                class C(int value) :
                    B(
                        value
                    ) { }
                """
            );

    [Test]
    public Task Fix_collection_with_arguments_preserves_collection_exterior()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithFixIterations();

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net80;
        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectParseOptions(
                    projectId,
                    ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!).WithLanguageVersion(LanguageVersion.Preview)
                )
        );

        return test.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.List<int> values = [with↓(
            capacity: 4)↑, 1, 2];
            }
            """,
            """
            class C
            {
                System.Collections.Generic.List<int> values = [with(
                    capacity: 4
                ), 1, 2];
            }
            """
        );
    }

    [Test]
    public Task Fix_conditional_member_invocation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M(string value)
                    {
                        value?.Substring(
                startIndex: 0, length: 1);
                    }↑
                }
                """,
                """
                class C
                {
                    void M(string value)
                    {
                        value?.Substring(
                            startIndex: 0,
                            length: 1
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_delegate_invocation_and_conditional_invoke() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M(System.Action<int, int> callback)
                    {
                        callback(
                1, 2);
                        callback?.Invoke(
                3, 4);
                    }↑
                }
                """,
                """
                class C
                {
                    void M(System.Action<int, int> callback)
                    {
                        callback(
                            1,
                            2
                        );
                        callback?.Invoke(
                            3,
                            4
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_function_pointer_invocation()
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
            unsafe class C
            {
                ↓void M(delegate*<int, int, void> callback)
                {
                    callback(
            1
            , 2);
                }↑
            }
            """,
            """
            unsafe class C
            {
                void M(delegate*<int, int, void> callback)
                {
                    callback(
                        1
                        ,
                        2
                    );
                }
            }
            """
        );
    }

    [Test]
    public Task Fix_dynamic_invocation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M(dynamic callback)
                    {
                        callback(
                1, value: 2);
                    }↑
                }
                """,
                """
                class C
                {
                    void M(dynamic callback)
                    {
                        callback(
                            1,
                            value: 2
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_generic_invocation_uses_name_start_not_type_argument_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        F<
                int
                            >(
                1, 2);
                    }↑
                    void F<T>(T first, T second) { }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        F<
                int
                            >(
                            1,
                            2
                        );
                    }
                    void F<T>(T first, T second) { }
                }
                """
            );

    [Test]
    public Task Fix_nested_invocation_and_creation_lists_compose_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        System.Console.WriteLine(new System.Tuple<int, int>(System.Math.Max(1,
                2), 3));
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Console.WriteLine(
                            new System.Tuple<int, int>(
                                System.Math.Max(
                                    1,
                                    2
                                ),
                                3
                            )
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_nested_implicit_creation_list_compose_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        F(new(1,
                2));
                    }↑
                    void F(System.Tuple<int, int> value) { }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        F(
                            new(
                                1,
                                2
                            )
                        );
                    }
                    void F(System.Tuple<int, int> value) { }
                }
                """
            );

    [Test]
    public Task Fix_nested_nameof_preserves_attribute_argument_list_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                [System.Obsolete(

                    nameof↓(
                C)↑

                  )]
                class C { }
                """,
                """
                [System.Obsolete(

                    nameof(
                        C
                    )

                  )]
                class C { }
                """
            );

    [Test]
    public Task Fix_nested_invocation_preserves_bracketed_argument_list_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value = (new int[3])[

                        System.Math.Max↓(
                0, 1)↑

                      ];
                }
                """,
                """
                class C
                {
                    int value = (new int[3])[

                        System.Math.Max(
                            0,
                            1
                        )

                      ];
                }
                """
            );

    [Test]
    public Task Fix_nested_invocation_preserves_omitted_creation_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public int Value;
                    C value = new C { Value = System.Math.Max↓(
                1, 2)↑ };
                }
                """,
                """
                class C
                {
                    public int Value;
                    C value = new C { Value = System.Math.Max(
                        1,
                        2
                    ) };
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_short_lists_in_multiline_primary_base_and_creation_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class B(int first, int second) { }
            class C(int value) :
                B(value, value)
            {
                System.Tuple<int, int> pair =
                    new(1, 2);
                C other = new C(0)
                {
                };
            }
            """
        );

    [Test]
    public Task Fix_empty_implicit_creation_preserves_multiline_shape() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    object value = new↓(

                        // reserved

                         )↑;
                }
                """,
                """
                class C
                {
                    object value = new(
                    // reserved
                    );
                }
                """
            );

    [Test]
    public Task Fix_implicit_creation_expands_for_full_line_prefix_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int, int> longFieldName = new↓(1, 2)↑;
                }
                """,
                """
                class C
                {
                    System.Tuple<int, int> longFieldName = new(
                        1,
                        2
                    );
                }
                """
            );

    [Test]
    public Task Fix_primary_base_expands_for_exterior_comment_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                class B(int value) { }
                class C() : B↓(1)↑ { } // This exterior comment remains longer than the configured maximum line length.
                """,
                """
                class B(int value) { }
                class C() : B(
                    1
                ) { } // This exterior comment remains longer than the configured maximum line length.
                """
            );

    [Test]
    public Task Fix_collection_with_arguments_expands_for_exterior_suffix_width()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithFixIterations()
                .WithMaxLineLength(80);

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net80;
        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectParseOptions(
                    projectId,
                    ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!).WithLanguageVersion(LanguageVersion.Preview)
                )
        );

        return test.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.List<int> values = [with↓(capacity: 4)↑, 11111, 22222, 33333];
            }
            """,
            """
            class C
            {
                System.Collections.Generic.List<int> values = [with(
                    capacity: 4
                ), 11111, 22222, 33333];
            }
            """
        );
    }

    [Test]
    public Task Fix_primary_base_preserves_detached_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B(int value) { }
                class C(int value) : B
                    ↓(
                value)↑ { }
                """,
                """
                class B(int value) { }
                class C(int value) : B
                    (
                        value
                    ) { }
                """
            );

    [Test]
    public Task Fix_parenthesized_invoked_expression_inherits_start_not_closer_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M(System.Action<int, int> first, System.Action<int, int> second)
                    {
                        (first ??
                second
                            )(
                1, 2);
                    }↑
                }
                """,
                """
                class C
                {
                    void M(System.Action<int, int> first, System.Action<int, int> second)
                    {
                        (first ??
                second
                            )(
                            1,
                            2
                        );
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_empty_creation_list_despite_exterior_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    object extraordinarilyLongFieldName = new();
                }
                """
            );
}

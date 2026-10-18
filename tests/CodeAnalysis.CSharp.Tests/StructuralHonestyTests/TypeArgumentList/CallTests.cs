using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class CallTests
{
    [Test]
    public Task Fix_property_invocation_remeasures_prefix_after_argument_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    object Property => System.Tuple.Create<int, string>(1, null);
                }↑
                """,
                """
                class C
                {
                    object Property => System.Tuple.Create<
                        int,
                        string
                    >(
                        1,
                        null
                    );
                }
                """
            );

    [Test]
    public Task Fix_property_creation_remeasures_prefix_after_argument_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    object Property => new System.Tuple<int, string>(1, null);
                }↑
                """,
                """
                class C
                {
                    object Property => new System.Tuple<
                        int,
                        string
                    >(
                        1,
                        null
                    );
                }
                """
            );

    [Test]
    public Task Fix_enclosing_argument_width_before_nested_call_type_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        System.Console.WriteLine(System.Linq.Enumerable.Empty<int>());
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Console.WriteLine(
                            System.Linq.Enumerable.Empty<int>()
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_child_name_join_removes_value_list_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        System.Console.WriteLine(System.Linq.Enumerable.Empty
                            <int>());
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Console.WriteLine(System.Linq.Enumerable.Empty<int>());
                    }
                }
                """
            );

    [Test]
    public Task Fix_sufficient_creation_value_split_keeps_types_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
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
                    object value = new System.Tuple<int, int>(
                        1234,
                        5678
                    );
                }
                """
            );

    [Test]
    public Task Fix_conditional_invocation_value_arguments_before_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(44)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(C instance)
                    {
                        instance?.F<int, string>(1000, 2000);
                    }
                    void F<T, U>(int a, int b) { }
                }↑
                """,
                """
                class C
                {
                    void M(C instance)
                    {
                        instance?.F<int, string>(
                            1000,
                            2000
                        );
                    }
                    void F<T, U>(int a, int b) { }
                }
                """
            );

    [Test]
    public Task Fix_empty_invocation_skips_value_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(44)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        System.Linq.Enumerable.Empty<System.Tuple<int, string>>();
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Linq.Enumerable.Empty<
                            System.Tuple<int, string>
                        >();
                    }
                }
                """
            );

    [Test]
    public Task Fix_creation_without_value_list_preserves_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(44)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    object value = new System.Collections.Generic.List<int> { 1, 2 };
                }↑
                """,
                """
                class C
                {
                    object value = new System.Collections.Generic.List<
                        int
                    > { 1, 2 };
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_type_and_empty_value_lists() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    object value = new System.Collections.Generic.List<
                        System.String
                    >();
                }
                """
            );
}

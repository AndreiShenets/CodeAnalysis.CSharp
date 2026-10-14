using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ArgumentList;

public class HostTests
{
    [Test]
    public Task Fix_method_reconciles_expression_placement_after_argument_child_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int M() ↓ASCA0001↓=> F↓ASCA0001↓(() => ↓{ return 1; }↑)↑↑;
                    static int F(System.Func<int> value) => value();
                }
                """,
                """
                class C
                {
                    int M() =>
                        F(
                            () => {
                                return 1;
                            }
                        );
                    static int F(System.Func<int> value) => value();
                }
                """
            );

    [Test]
    public Task Fix_detached_invocation_opener_preserves_parent_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine
                    ↓(
                1)↑;
                """,
                """
                System.Console.WriteLine
                    (
                        1
                    );
                """
            );

    [Test]
    public Task Fix_attached_creation_list_uses_type_start_not_its_closing_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    object value = new
                        System.Tuple<
                int>↓(
                1)↑;
                }
                """,
                """
                class C
                {
                    object value = new
                        System.Tuple<
                int>(
                            1
                        );
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_short_list_after_multiline_type_and_empty_or_omitted_creation_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                object value = new System.Tuple<
            int>(1);
                object empty = new object();
                object omitted = new object { };
            }
            """
        );

    [Test]
    public Task Fix_list_and_nested_block_report_independent_changes_and_reconcile_expansion_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> value = F↓ASCA0001↓(() => ↓{ return 1; }↑)↑;
                    static System.Func<int> F(System.Func<int> value) => value;
                }
                """,
                """
                class C
                {
                    System.Func<int> value = F(
                        () => {
                            return 1;
                        }
                    );
                    static System.Func<int> F(System.Func<int> value) => value;
                }
                """
            );

    [Test]
    public Task Fix_creation_arguments_inherit_continued_type_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int> value = new
                        System.Tuple<int>↓(
                1)↑;
                }
                """,
                """
                class C
                {
                    System.Tuple<int> value = new
                        System.Tuple<int>(
                            1
                        );
                }
                """
            );

    [Test]
    public Task Fix_invocation_in_field_reports_list_and_preserves_parent_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value = System.Math.Max↓(
                1, 2)↑;
                }
                """,
                """
                class C
                {
                    int value = System.Math.Max(
                        1,
                        2
                    );
                }
                """
            );
}

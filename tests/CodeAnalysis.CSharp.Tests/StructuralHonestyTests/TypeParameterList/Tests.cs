using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterList;

public class Tests
{
    [Test]
    public Task No_diagnostic_for_short_inline_lists_regardless_of_entry_count() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class One<T> { }
            class Many<T, U, V, W, X, Y, Z> { }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_single_entry_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<
                T
            >
            { }
            """
        );

    [Test]
    public Task No_diagnostic_for_multiline_exterior_content() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /* preceding
             * documentation */
            class C<T, U> /* following
               explanation */
            {
            }
            """
        );

    [Test]
    public Task Diagnostic_for_independently_discovered_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C↓<T,
            U>↑
            { }
            """
        );

    [Test]
    public Task Diagnostic_reports_method_and_list_independent_changes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                ↓ASCA0001↓void M↓<T,
            U>↑() { }↑
            }
            """
        );

    [Test]
    public Task Fix_single_entry_physical_multiline_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C↓<T
                >↑
                { }
                """,
                """
                class C<
                    T
                >
                { }
                """
            );

    [Test]
    public Task Fix_independently_normalizes_partial_class_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C↓<T,
                U>↑
                { }
                """,
                """
                class C<
                    T,
                    U
                >
                { }
                """
            );
}

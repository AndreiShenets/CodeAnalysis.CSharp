using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

[Skip("All current test classes are temporarily skipped.")]
public class WidthTests
{
    [Test]
    public Task Fix_width_counts_tabs_with_custom_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓interface IFirstLongName { }
                interface ISecondName { }
                class C
                	: IFirstLongName, ISecondName
                { }↑
                """,
                """
                interface IFirstLongName { }
                interface ISecondName { }
                class C
                	: IFirstLongName,
                	ISecondName
                { }
                """
            );

    [Test]
    public Task Fix_width_includes_current_declaration_prefix_and_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C : IFirst, ISecond { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C : IFirst,
                    ISecond { }
                """
            );

    [Test]
    public Task No_diagnostic_for_enclosing_and_neighboring_declaration_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }
                class Outer { class C : IFirst, ISecond { } class ExceptionallyLongNeighbor { } }
                """
            );

    [Test]
    public Task No_diagnostic_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                interface IFirstLongName { }
                interface ISecondName { }
                class C
                    : IFirstLongName, ISecondName
                { }
                """
            );

    [Test]
    public Task No_diagnostic_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                interface IFirstLongName { }
                interface ISecondName { }
                class C
                    : IFirstLongName, ISecondName
                { }
                """
            );

    [Test]
    public Task Fix_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓interface IFirstLongName { }
                interface ISecondName { }
                class C
                    : IFirstLongName, ISecondName
                { }↑
                """,
                """
                interface IFirstLongName { }
                interface ISecondName { }
                class C
                    : IFirstLongName,
                    ISecondName
                { }
                """
            );

    [Test]
    public Task Fix_entry_chopping_suffices_without_argument_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓interface ILongMarkerName { }
                class B(int x, int y) { }
                class C()
                    : B(1, 2), ILongMarkerName
                { }↑
                """,
                """
                interface ILongMarkerName { }
                class B(int x, int y) { }
                class C()
                    : B(1, 2),
                    ILongMarkerName
                { }
                """
            );

    [Test]
    public Task Fix_argument_width_before_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓interface IMarker { }
                class B(int x, int y) { }
                class C(int a, int b) : B(a, b), IMarker
                { }↑
                """,
                """
                interface IMarker { }
                class B(int x, int y) { }
                class C(int a, int b) : B(
                    a,
                    b
                ),
                    IMarker
                { }
                """
            );

    [Test]
    public Task Fix_constraint_section_suffices_before_base_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C<T> : IFirst, ISecond where T : class { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C<T> : IFirst, ISecond
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_join_and_indent_before_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                ↓interface IFirstLongName { }
                interface ISecondName { }
                class C
                    :
                                 IFirstLongName, ISecondName
                { }↑
                """,
                """
                interface IFirstLongName { }
                interface ISecondName { }
                class C
                    : IFirstLongName, ISecondName
                { }
                """
            );

    [Test]
    public Task No_diagnostic_exhausted_single_type_overlength() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                interface IUnavoidablyLongContractName { }
                class C
                    : IUnavoidablyLongContractName
                { }
                """
            );

    [Test]
    public Task No_diagnostic_overlong_exterior_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                interface IFirstLongName { }
                interface ISecondName { }
                class C
                    : IFirstLongName, ISecondName
                // An overlong exterior comment does not trigger entry chopping.
                { }
                """
            );
}

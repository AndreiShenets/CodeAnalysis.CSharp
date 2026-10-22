using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Fix_record_primary_join_precedes_attribute_and_constraint_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record B(int Value);
                [System.Serializable] record C<T>() : B
                    (1) where T : class;↑
                """,
                """
                record B(int Value);
                [System.Serializable] record C<T>() : B(1) where T : class;
                """
            );

    [Test]
    public Task Fix_primary_join_removes_header_multiline_trigger_before_constraint_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C<T>() : B
                    (1) where T : class { }↑
                """,
                """
                class B(int value) { }
                class C<T>() : B(1) where T : class { }
                """
            );

    [Test]
    public Task Fix_primary_base_join_precedes_base_list_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IMarker { }
                class B(int value) { }
                class C(int value)
                    : B
                        (value), IMarker
                { }↑
                """,
                """
                interface IMarker { }
                class B(int value) { }
                class C(int value)
                    : B(value), IMarker
                { }
                """
            );

    [Test]
    public Task Fix_composes_base_entries_and_primary_arguments_after_entry_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IMarker { }
                class B(int first, int second) { }
                class C(int value) :
                B(value,
                value), IMarker
                { }↑
                """,
                """
                interface IMarker { }
                class B(int first, int second) { }
                class C(int value) :
                    B(
                        value,
                        value
                    ),
                    IMarker
                { }
                """
            );

    [Test]
    public Task Fix_width_chops_two_entries_at_parent_retained_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓interface IFirstLongContractName { }
                interface ISecondLongContractName { }
                class C
                    : IFirstLongContractName, ISecondLongContractName
                { }↑
                """,
                """
                interface IFirstLongContractName { }
                interface ISecondLongContractName { }
                class C
                    : IFirstLongContractName,
                    ISecondLongContractName
                { }
                """
            );

    [Test]
    public Task Fix_joins_leading_colon_before_multiline_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C
                    :

                IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst, ISecond
                { }
                """
            );

    [Test]
    public Task Fix_trailing_colon_separation_chops_fitting_pair() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C :
                    IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C :
                    IFirst,
                    ISecond
                { }
                """
            );
}

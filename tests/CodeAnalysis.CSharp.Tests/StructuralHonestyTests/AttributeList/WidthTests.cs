using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class WidthTests
{
    [Test]
    public Task No_diagnostic_at_limit_minus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                [System.Obsolete] struct S { }
                """
            );

    [Test]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                [System.Obsolete] struct S { }
                """
            );

    [Test]
    public Task Fix_exterior_at_limit_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓[System.Obsolete] struct S { }↑
                """,
                """
                [System.Obsolete]
                struct S { }
                """
            );

    [Test]
    public Task Fix_exterior_width_splits_whole_sequence_without_expanding_short_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] struct S { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                struct S { }
                """
            );

    [Test]
    public Task Fix_rightmost_list_expansion_leaves_earlier_short_list_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓[System.CLSCompliant(false)][System.Obsolete, System.Serializable] struct S { }↑
                """,
                """
                [System.CLSCompliant(false)]
                [
                    System.Obsolete,
                    System.Serializable
                ]
                struct S { }
                """
            );

    [Test]
    public Task Fix_remaining_overlong_earlier_list_expands_after_rightmost_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓[System.CLSCompliant(false), System.Serializable][System.Obsolete, System.Diagnostics.DebuggerDisplay("S")]
                struct S { }↑
                """,
                """
                [
                    System.CLSCompliant(false),
                    System.Serializable
                ]
                [
                    System.Obsolete,
                    System.Diagnostics.DebuggerDisplay("S")
                ]
                struct S { }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_opaque_argument_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                [
                    System.Obsolete("This delegated attribute argument remains unavoidably long.")
                ]
                struct S { }
                """
            );

    [Test]
    public Task Fix_exterior_before_method_arrow_width_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] int M() => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    int M() => 0;
                }
                """
            );

    [Test]
    public Task Fix_exterior_before_constructor_block_width_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public C() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public C() { }
                }
                """
            );

    [Test]
    public Task Fix_exterior_before_constructor_arrow_width_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] C() => System.GC.KeepAlive(0);
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C() => System.GC.KeepAlive(0);
                }
                """
            );
}

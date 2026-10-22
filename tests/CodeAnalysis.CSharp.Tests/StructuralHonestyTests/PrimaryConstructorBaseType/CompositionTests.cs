using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.PrimaryConstructorBaseType;

[Skip("All current test classes are temporarily skipped.")]
public class CompositionTests
{
    [Test]
    public Task Fix_join_reconciles_attached_argument_and_closer_baselines_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int first, int second) { }
                class C(int value)
                    : B
                        (
                            value, value
                        )
                { }↑
                """,
                """
                class B(int first, int second) { }
                class C(int value)
                    : B(
                        value,
                        value
                    )
                { }
                """
            );

    [Test]
    public Task Fix_protected_detached_multiline_arguments_use_opener_relative_offsets() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int first, int second) { }
                class C(int value)
                    : B // arguments
                (
                value, value)
                { }↑
                """,
                """
                class B(int first, int second) { }
                class C(int value)
                    : B // arguments
                        (
                            value,
                            value
                        )
                { }
                """
            );

    [Test]
    public Task Fix_protected_compact_list_normalizes_opener_without_chopping_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int first, int second) { }
                class C(int value)
                    : B // arguments
                (value, value)
                { }↑
                """,
                """
                class B(int first, int second) { }
                class C(int value)
                    : B // arguments
                        (value, value)
                { }
                """
            );

    [Test]
    public Task Fix_delegated_generic_type_interior_preserved_and_attached_list_uses_type_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B<T>(int value) { }
                class C(int value)
                    : B<
                  /* type
                 exact */ int
                 >
                        (
                value)
                { }↑
                """,
                """
                class B<T>(int value) { }
                class C(int value)
                    : B<
                  /* type
                 exact */ int
                 >(
                        value
                    )
                { }
                """
            );

    [Test]
    public Task Fix_join_preserves_argument_literal_and_attached_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(string text) { }
                class C()
                    : B
                (/* opener
                 exact */ @"first

                 last")
                { }↑
                """,
                """
                class B(string text) { }
                class C()
                    : B(/* opener
                 exact */
                        @"first

                 last"
                    )
                { }
                """
            );

    [Test]
    public Task Fix_authored_empty_multiline_list_remains_multiline_after_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B { }
                class C()
                    : B
                (

                )
                { }↑
                """,
                """
                class B { }
                class C()
                    : B(
                    )
                { }
                """
            );

    [Test]
    public Task Fix_join_before_width_preserves_fitting_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                    : B
                                                                (value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                    : B(value)
                { }
                """
            );
}

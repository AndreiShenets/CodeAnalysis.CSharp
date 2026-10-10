using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.Joining;

public class Tests
{
    [Test]
    public Task Fix_join_removes_only_multiline_trigger_before_attribute_and_compact_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M

                        () { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete] void M() { }
                }
                """
            );

    [Test]
    public Task Fix_join_removes_only_multiline_trigger_before_attribute_and_expression_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] int M

                        (int value) => value;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete] int M(int value) => value;
                }
                """
            );

    [Test]
    public Task Fix_join_uses_detached_multiline_type_parameter_start_for_list_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M
                        <T,
                U
                                    >

                (
                T first, U second
                ) { }↑
                }
                """,
                """
                class C
                {
                    void M
                        <T,
                U
                                    >(
                            T first,
                            U second
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_join_introduces_overlength_then_parameter_chopping_avoids_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void Method
                        (int first, int second) { }↑
                }
                """,
                """
                class C
                {
                    public static void Method(
                        int first,
                        int second
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_directive_and_disabled_text_barrier_preserves_detachment_with_first_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                class C
                {
                    ↓void M

                #if FIRST

                 (int first)
                #else

                  (string second)
                #endif
                    { }↑
                }
                """,
                """
                class C
                {
                    void M
                #if FIRST
                        (int first)
                #else

                  (string second)
                #endif
                    { }
                }
                """
            );

    [Test]
    public Task Fix_directive_and_disabled_text_barrier_preserves_detachment_with_second_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M

                #if FIRST

                 (int first)
                #else

                  (string second)
                #endif
                    { }↑
                }
                """,
                """
                class C
                {
                    void M
                #if FIRST

                 (int first)
                #else
                        (string second)
                #endif
                    { }
                }
                """
            );

    [Test]
    public Task Fix_trailing_single_line_block_comment_protects_detached_parameter_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M /* parameters */

                (int value) { }↑
                }
                """,
                """
                class C
                {
                    void M /* parameters */
                        (int value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_standalone_multiline_comment_protects_opener_and_composes_with_list_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M

                  /* parameters
                    explanation */ (
                int value
                ) { }↑
                }
                """,
                """
                class C
                {
                    void M
                        /* parameters
                          explanation */
                        (
                            int value
                        )
                    { }
                }
                """
            );
}

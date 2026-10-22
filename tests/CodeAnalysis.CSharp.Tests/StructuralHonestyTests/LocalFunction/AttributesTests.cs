using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

[Skip("All current test classes are temporarily skipped.")]
public class AttributesTests
{
    [Test]
    public Task No_diagnostic_for_single_line_local_function_with_inline_attributes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    [System.Obsolete] static void Local() { }
                }
            }
            """
        );

    [Test]
    public Task Fix_local_multiline_attribute_preserves_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete(/* attribute
                 preserve this interior */ "old")] void Local() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [
                            System.Obsolete(/* attribute
                 preserve this interior */ "old")
                        ]
                        void Local() { }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_only_local_terminator_comment_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    [System.Obsolete] int Local() => 0; /* attached
             preserve this interior */
                }
            }
            """
        );

    [Test]
    public Task Fix_separates_local_header_preserving_attribute_grouping_and_inline_body_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete] [System.Diagnostics.DebuggerStepThrough] void Local(
                            int value
                        ) {
                            System.Console.WriteLine(value);
                        }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        void Local(
                            int value
                        ) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_separates_local_attributes_after_child_body_formatting_preserving_attached_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete] /* attached */ void Local() { return; }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete] /* attached */
                        void Local() {
                            return;
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_separates_static_local_expression_body_without_enabling_arrow_formatting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete] static int Local() =>
                0;
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        static int Local() =>
                0;
                    }
                }
                """
            );

    [Test]
    public Task Fix_constructor_block_composes_local_attributes_and_host_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    C() {
                        [System.Obsolete] void
                            Local() { return; }
                    }
                }↑
                """,
                """
                class C
                {
                    C()
                    {
                        [System.Obsolete]
                        void
                            Local() {
                            return;
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_aligns_local_header_across_directive_without_changing_directive_or_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete]
                #pragma warning disable CS0618
                            void Local()
                        { }
                #pragma warning restore CS0618
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                #pragma warning disable CS0618
                        void Local()
                        { }
                #pragma warning restore CS0618
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_already_separated_multiline_local_function() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    [System.Obsolete]
                    void Local(
                        int value
                    ) {
                        System.Console.WriteLine(value);
                    }
                }
            }
            """
        );

    [Test]
    public Task Fix_separates_local_attributes_after_parameter_width_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete] void Local(int firstParameter, int secondParameter) { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        void Local(
                            int firstParameter,
                            int secondParameter
                        ) { }
                    }
                }
                """
            );
}

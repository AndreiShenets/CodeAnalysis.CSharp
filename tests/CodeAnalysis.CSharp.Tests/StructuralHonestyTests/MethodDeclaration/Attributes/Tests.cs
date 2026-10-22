using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.Attributes;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Fix_composes_attribute_separation_with_semicolon_only_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    [System.Obsolete] public abstract int M() /* explanation
                 unchanged */;
                }↑
                """,
                """
                abstract class C
                {
                    [System.Obsolete]
                    public abstract int M() /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_composes_attribute_arrow_and_semicolon_comment_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public int M() => 1 /* explanation
                 unchanged */;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public int M() =>
                        1 /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_attribute_with_single_line_semicolon_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] int M() => 1 /* explanation */;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_attribute_with_multiline_comment_after_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] int M() => 1; /* explanation
             unchanged */
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_declaration_with_inline_attributes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] static void M(int value) { }
            }
            """
        );

    [Test]
    public Task Fix_multiline_attribute_without_moving_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete(/* attribute
                 preserve this interior */ "old")] void M() { }
                }↑
                """,
                """
                class C
                {
                    [
                        System.Obsolete(/* attribute
                 preserve this interior */ "old")
                    ]
                    void M() { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_only_trailing_terminator_comment_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] void M() { } /* attached
             preserve this interior */
            }
            """
        );

    [Test]
    public Task Fix_separates_attributes_from_authored_multiline_header_at_modifier_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] static
                        void M()
                    { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    static
                        void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_separates_attributes_from_authored_multiline_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] void M()
                    {
                        return;
                    }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_separates_attributes_when_composed_body_formatting_makes_declaration_multiline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] void M() { return; }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_width_attribute_split_avoids_body_movement_and_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] void M(int value) { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M(int value) { }
                }
                """
            );

    [Test]
    public Task Fix_separates_attributes_from_multiline_expression_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] static int M() =>
                        0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    static int M() =>
                        0;
                }
                """
            );

    [Test]
    public Task Fix_preserves_attribute_list_interiors_grouping_and_attached_boundary_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete(/* attribute
                 preserve this interior */ "old")]

                    [System.Diagnostics.DebuggerStepThrough] /* attached */ void M()
                    { }
                }↑
                """,
                """
                class C
                {
                    [
                        System.Obsolete(/* attribute
                 preserve this interior */ "old")
                    ]

                    [System.Diagnostics.DebuggerStepThrough] /* attached */
                    void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_separates_attributes_using_tab_baseline_and_configured_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithEndOfLine("lf")
            .VerifyAsync(
                """
                ↓class C
                {
                	[System.Obsolete] static void M()
                	{
                		return;
                	}
                }↑
                """,
                """
                class C
                {
                	[System.Obsolete]
                	static void M()
                	{
                		return;
                	}
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_already_separated_multiline_declaration() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete]
                static void M(int value)
                {
                    System.Console.WriteLine(value);
                }
            }
            """
        );

    [Test]
    public Task Fix_separates_attributes_after_lambda_block_expansion_in_one_application() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] System.Action M() => () => { return; };
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Action M() =>
                        () => {
                            return;
                        };
                }
                """
            );
}

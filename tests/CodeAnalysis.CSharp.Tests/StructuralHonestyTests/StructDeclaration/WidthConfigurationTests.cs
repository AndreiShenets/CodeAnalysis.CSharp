using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.StructDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class WidthConfigurationTests
{
    [Test]
    public Task No_diagnostic_for_tabs_inside_and_outside_indentation_at_custom_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                	struct S<T>	where T : class { }
                }
                """
            );

    [Test]
    public Task Fix_tabs_inside_and_outside_indentation_one_over_custom_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                	struct S<T>	where T : class { }
                }↑
                """,
                """
                class C
                {
                	struct S<T>
                		where T : class { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_default_tab_width_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                	struct S<T> where T : class { }
                }
                """
            );

    [Test]
    public Task Fix_custom_space_indentation_width_and_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(3)
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                ↓class C
                {
                   struct S<T> where T : class { }
                }↑
                """,
                """
                class C
                {
                   struct S<T>
                      where T : class { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_utf16_comment_width_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                struct S<T> /* 😀 */ where T : class { }
                """
            );

    [Test]
    public Task Fix_utf16_comment_width_one_over_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                ↓struct S<T> /* 😀 */ where T : class { }↑
                """,
                """
                struct S<T> /* 😀 */
                    where T : class { }
                """
            );
}

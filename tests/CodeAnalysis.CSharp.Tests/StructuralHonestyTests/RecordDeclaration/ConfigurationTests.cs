using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task Fix_tab_section_and_flat_clause_baselines_with_custom_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                    record C<T, U>
                    where T : class,
                new() where U : class;
                }↑
                """,
                """
                class Outer
                {
                    record C<T, U>
                		where T
                			: class,
                			new()
                		where U : class;
                }
                """
            );

    [Test]
    public Task Fix_two_space_section_baseline_after_continued_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓public record class
                  C<T, U> where T : class where U : class;↑
                """,
                """
                public record class
                  C<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_configured_eol_preserves_final_exterior_eol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓record C<T, U>\r\nwhere T : class\r\nwhere U : class\r\n;↑",
                "record C<T, U>\n    where T : class\n    where U : class\r\n;"
            );

    [Test]
    public Task Fix_inferred_crlf_used_for_new_section_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓record C<T, U, V> where T : class where U : class where V : class;\r\n↑",
                "record C<T, U, V>\r\n    where T : class\r\n    where U : class\r\n    where V : class;\r\n"
            );

    [Test]
    public Task Fix_configured_cr_used_for_owned_section_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓record C<T, U>\nwhere T : class where U : class;↑",
                "record C<T, U>\r    where T : class\r    where U : class;"
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class WidthMeasurementTests
{
    [Test]
    public Task Fix_nested_sections_ignore_exterior_width_after_outer_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓record Outer<T>
                where T : class { record Inner<U>
                where U : class; } class LongTrailingTypeName { }↑
                """,
                """
                record Outer<T>
                    where T : class { record Inner<U>
                    where U : class; }
                class LongTrailingTypeName { }
                """
            );

    [Test]
    public Task Fix_list_normalization_does_not_split_type_parameters_for_enclosing_prefix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                ↓class Container { record R<T>(
                int Value) where T : class; }↑
                """,
                """
                class Container { record R<T>(
                    int Value
                )
                    where T : class; }
                """
            );

    [Test]
    public Task Fix_section_normalization_does_not_expand_clause_for_following_declaration() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                ↓record R<T>
                where T : class; class LongTrailingTypeName { }↑
                """,
                """
                record R<T>
                    where T : class;
                class LongTrailingTypeName { }
                """
            );

    [Test]
    public Task Fix_root_separation_preserves_fitting_record_class_with_overlong_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class LongContainingTypeName { record class R<T> where T : class; } class LongFollowingTypeName { }↑
                """,
                """
                class LongContainingTypeName { record class R<T> where T : class; }
                class LongFollowingTypeName { }
                """
            );

    [Test]
    public Task No_diagnostic_for_utf16_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                record R<T> /* 😀 */ where T : class;
                """
            );

    [Test]
    public Task Fix_utf16_full_line_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓record R<T> /* 😀 */ where T : class;↑
                """,
                """
                record R<T> /* 😀 */
                    where T : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_nonleading_tab_at_custom_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentSize(3)
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                record R<T>	where T : class;
                """
            );

    [Test]
    public Task Fix_nonleading_tab_counts_custom_indent_size_for_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(3)
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓record R<T>	where T : class;↑
                """,
                """
                record R<T>
                   where T : class;
                """
            );

    [Test]
    public Task Fix_nested_tab_indentation_counts_custom_width_before_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                	record R<T> where T : class;
                }↑
                """,
                """
                class C
                {
                	record R<T>
                		where T : class;
                }
                """
            );
}

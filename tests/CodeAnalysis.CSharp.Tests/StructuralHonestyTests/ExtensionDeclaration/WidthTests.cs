using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

public class WidthTests
{
    [Test]
    public Task Fix_section_one_above_limit_stops_before_clause_and_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value) where T : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_whole_section_moves_even_when_only_last_clause_causes_overlength() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T, U>((T, U) value) where T : class where U : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_section_move_leaves_clause_exactly_at_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value) where T : class, System.IDisposable, new()
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class, System.IDisposable, new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_rightmost_clause_expands_before_receiver_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension<T, U>((T, U) value) where T : class ↓where U : class, System.IDisposable, new()↑
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T : class
                        where U
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_clause_width_processing_continues_left_when_needed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension<T, U>((T, U) value) ↓where T : class, System.IDisposable, new()↑ ↓where U : class, System.IDisposable, new()↑
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T
                            : class,
                            System.IDisposable,
                            new()
                        where U
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_receiver_fallback_stops_before_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension<T>↓(T longReceiverParameterName)↑ where T : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(
                        T longReceiverParameterName
                    )
                        where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_final_generic_fallback_preserves_earlier_receiver_and_clause_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension↓<TNameIsLongEnough>↑↓(TNameIsLongEnough value)↑ ↓where TNameIsLongEnough : class↑
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<
                        TNameIsLongEnough
                    >(
                        TNameIsLongEnough value
                    )
                        where TNameIsLongEnough
                            : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_member_normalization_removes_section_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(70)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class { ↓ASCA0001↓public void M() ↓{ return; }↑↑ }
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class { public void M()
                    {
                        return;
                    } }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_width_confined_to_containing_declaration_prefix() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                static class Extensions { extension<T>(T value) where T : class { } }
                """
            );

    [Test]
    public Task Fix_member_changes_do_not_include_containing_declaration_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(70)
            .VerifyAsync(
                """
                static class Extensions { extension<T>(T value) where T : class { ↓ASCA0001↓public void M() ↓{ return; }↑↑ } }
                """,
                """
                static class Extensions { extension<T>(T value) where T : class { public void M()
                {
                    return;
                } } }
                """
            );

    [Test]
    public Task No_diagnostic_for_width_confined_to_adjacent_declaration() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class { } public static int exceptionallyLongFieldName;
                }
                """
            );

    [Test]
    public Task Fix_required_section_indentation_removes_clause_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value)
                                                where T : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class
                    { }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

public class ConstraintSectionDiscoveryTests
{
    [Test]
    public Task Fix_top_level_parameter_fallback_remeasures_prefix_after_section_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                System.Console.WriteLine(); ↓void Local<T>(int value) where T : class { }↑
                """,
                """
                System.Console.WriteLine(); void Local<T>(
                    int value
                )
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_top_level_section_retains_suffix_pressure_after_actual_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓void Local<T>() where T : class { }↑ System.Console.WriteLine();
                """,
                """
                void Local<T>()
                    where T
                        : class { } System.Console.WriteLine();
                """
            );

    [Test]
    public Task Fix_top_level_section_measures_current_full_line_prefix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                System.Console.WriteLine(); ↓void Local<T>() where T : class { }↑
                """,
                """
                System.Console.WriteLine(); void Local<T>()
                    where T : class { }
                """
            );

    [Test]
    public Task Diagnostic_for_top_level_local_with_single_parent_only_violation() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓void Local<T>()
                where T : class { }↑
                """
            );

    [Test]
    public Task Fix_top_level_local_discovers_and_corrects_its_own_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓void Local<T>()
                where T : class { }↑
                """,
                """
                void Local<T>()
                    where T : class { }
                """
            );
}

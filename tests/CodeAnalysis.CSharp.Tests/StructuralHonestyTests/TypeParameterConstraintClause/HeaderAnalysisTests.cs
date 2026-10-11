using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class HeaderAnalysisTests
{
    [Test]
    public Task Fix_single_clause_placement_is_discovered_by_the_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                 where T : class↑
                { }
                """,
                """
                class C<T>
                    where T : class
                { }
                """
            );

    [Test]
    public Task Fix_header_diagnostic_does_not_absorb_member_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                    where T : class where U : class,
                new()↑
                {
                    ↓void M() { return; }↑
                }
                """,
                """
                class C<T, U>
                    where T : class
                    where U
                        : class,
                        new()
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_canonical_header_does_not_report_a_member_as_a_header_violation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    where T : class
                {
                    ↓void M() { return; }↑
                }
                """,
                """
                class C<T>
                    where T : class
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Diagnostic_for_nested_constraint_headers_has_separate_owners() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C<T>
             where T : class↑
            {
                ↓class Nested<U>
                 where U : class↑
                { }
            }
            """
        );

    [Test]
    public Task Fix_extension_header_does_not_absorb_member_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value)
                     where T : class↑
                    {
                        ↓void M() { return; }↑
                    }
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class
                    {
                        void M()
                        {
                            return;
                        }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_headers_with_opaque_member_initializers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                where T : class
            {
                int value =
                1;
            }
            """
        );
}

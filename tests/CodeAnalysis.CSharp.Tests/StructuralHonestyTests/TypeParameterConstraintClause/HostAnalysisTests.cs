using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class HostAnalysisTests
{
    [Test]
    public Task Fix_single_clause_placement_is_discovered_by_the_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                 where T : class
                { }↑
                """,
                """
                class C<T>
                    where T : class
                { }
                """
            );

    [Test]
    public Task Fix_host_absorbs_section_and_member_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                    where T : class where U : class,
                new()
                {
                    void M() { return; }
                }↑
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
    public Task Fix_host_discovers_member_changes_under_canonical_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class
                {
                    void M() { return; }
                }↑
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
    public Task Diagnostic_for_nested_constraint_hosts_is_absorbed_by_outer_host() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C<T>
             where T : class
            {
                class Nested<U>
                 where U : class
                { }
            }↑
            """
        );

    [Test]
    public Task Fix_containing_type_absorbs_extension_section_and_member_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T>(T value)
                     where T : class
                    {
                        void M() { return; }
                    }
                }↑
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

    [Test]
    public Task Fix_member_expansion_removes_section_width_pressure_before_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C<T> where T : class { void M() { System.Console.WriteLine(123); } }↑
                """,
                """
                class C<T> where T : class { void M()
                {
                    System.Console.WriteLine(123);
                } }
                """
            );

    [Test]
    public Task No_diagnostic_after_member_expansion_removes_section_width_pressure() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C<T> where T : class { void M()
                {
                    System.Console.WriteLine(123);
                } }
                """
            );

    [Test]
    public Task Fix_delegate_chops_parameters_before_generic_list_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓delegate void D<T>(int first, int second)
                    where T : class;↑
                """,
                """
                delegate void D<T>(
                    int first,
                    int second
                )
                    where T : class;
                """
            );

    [Test]
    public Task Fix_delegate_continues_to_generic_list_only_when_parameters_are_insufficient() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓delegate void D<TFirstParameter, TSecondParameter>(int first, int second)
                    where TFirstParameter : class;↑
                """,
                """
                delegate void D<
                    TFirstParameter,
                    TSecondParameter
                >(
                    int first,
                    int second
                )
                    where TFirstParameter : class;
                """
            );

    [Test]
    public Task Fix_delegate_skips_empty_parameters_before_generic_list_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓delegate void D<TFirstParameter, TSecondParameter>()
                    where TFirstParameter : class;↑
                """,
                """
                delegate void D<
                    TFirstParameter,
                    TSecondParameter
                >()
                    where TFirstParameter : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_method_clause_when_only_following_members_exceed_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                interface I
                {
                    void M<T>()
                        where T : class; void N(); void O();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_method_clause_with_following_members_in_constrained_host() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                interface I<TOuter>
                    where TOuter : class
                {
                    void M<T>()
                        where T : class; void N(); void O();
                }
                """
            );

    [Test]
    public Task Fix_overlong_method_clause_inside_constrained_host_still_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓interface I<TOuter>
                    where TOuter : class
                {
                    void M<T>()
                        where T : class, System.IDisposable; void N(); void O();
                }↑
                """,
                """
                interface I<TOuter>
                    where TOuter : class
                {
                    void M<T>()
                        where T
                            : class,
                            System.IDisposable; void N(); void O();
                }
                """
            );

    [Test]
    public Task Fix_method_name_movement_rechecks_clause_width_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓interface I
                {
                    public void MethodWithVeryLongName<T>()
                        where T : System.IDisposable;
                }↑
                """,
                """
                interface I
                {
                    public void
                        MethodWithVeryLongName<T>()
                            where T
                                : System.IDisposable;
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.StructDeclaration;

public class CompositionTests
{
    [Test]
    public Task Fix_descendant_induced_primary_constructor_expansion_reconciles_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓struct S<T>(string value = nameof(System.String)) where T : class
                {
                    public string Value = value;
                }↑
                """,
                """
                struct S<T>(
                    string value = nameof(
                        System.String
                    )
                )
                    where T : class
                {
                    public string Value = value;
                }
                """
            );

    [Test]
    public Task Fix_primary_constructor_opener_baseline_after_type_parameter_width_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓struct S<TFirstLongName, TSecondLongName>
                    (int value) where TFirstLongName : class
                {
                    public int Value = value;
                }↑
                """,
                """
                struct S<
                    TFirstLongName,
                    TSecondLongName
                >
                    (int value)
                    where TFirstLongName : class
                {
                    public int Value = value;
                }
                """
            );

    [Test]
    public Task Fix_leading_colon_join_precedes_width_and_retains_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓struct S<T, U> where T
                :

                class, new() where U : class { }↑
                """,
                """
                struct S<T, U>
                    where T
                        : class,
                        new()
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_guarded_leading_colon_does_not_join_or_add_continuation_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U> where T
                : /* guard
                  exact */ /* next */ class, new() where U : class { }↑
                """,
                """
                struct S<T, U>
                    where T
                        : /* guard
                  exact */ /* next */
                        class,
                        new()
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_same_line_prefix_width_after_member_normalization_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class LongContainer { ↓ASCA0001↓struct S<T> where T : class { ↓void M() { return; }↑ }↑ }
                """,
                """
                class LongContainer { struct S<T>
                    where T : class { void M()
                {
                    return;
                } } }
                """
            );

    [Test]
    public Task Fix_sibling_on_canonical_constraint_continuation_before_resolving_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U>
                    where T
                        : class,
                        new() where U : class,
                new()
                { }↑
                """,
                """
                struct S<T, U>
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_opaque_multiline_constraint_moves_only_its_start_and_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U> where T : System.Collections.Generic.IEnumerable<
                  int

                  > where U : class { }↑
                """,
                """
                struct S<T, U>
                    where T
                        : System.Collections.Generic.IEnumerable<
                  int

                  >
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_required_primary_constructor_normalization_before_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓struct S<T>(int first,
                int second) where T : class
                {
                    public int Value = first + second;
                }↑
                """,
                """
                struct S<T>(
                    int first,
                    int second
                )
                    where T : class
                {
                    public int Value = first + second;
                }
                """
            );

    [Test]
    public Task Fix_required_type_parameter_list_places_section_before_clause_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓struct S<T,
                U> where T : class, System.IDisposable, new() where U : class
                { }↑
                """,
                """
                struct S<
                    T,
                    U
                >
                    where T : class, System.IDisposable, new()
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_nested_struct_and_method_have_independent_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct Outer<T> where T : class
                {
                    ↓ASCA0001↓struct Inner<U>
                where U : class
                    {
                        ↓void M() { return; }↑
                    }↑
                }
                """,
                """
                struct Outer<T> where T : class
                {
                    struct Inner<U>
                        where U : class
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
    public Task Fix_unconstrained_struct_traverses_supported_members_and_unsupported_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S
                {
                  public int Field
                    ;
                    public int P =>

                F↓(1,
                2)↑;
                    static int F(int x, int y) => x + y;
                }
                """,
                """
                struct S
                {
                  public int Field
                    ;
                    public int P =>

                F(
                            1,
                            2
                        );
                    static int F(int x, int y) => x + y;
                }
                """
            );

    [Test]
    public Task Fix_section_and_supported_list_through_unsupported_property_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T>
                where T : class
                {
                  public int Field
                    ;
                    public int P =>

                F↓(1,
                2)↑;
                    static int F(int x, int y) => x + y;
                }↑
                """,
                """
                struct S<T>
                    where T : class
                {
                  public int Field
                    ;
                    public int P =>

                F(
                            1,
                            2
                        );
                    static int F(int x, int y) => x + y;
                }
                """
            );

    [Test]
    public Task Fix_method_normalization_removes_constraint_section_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                struct S<T> where T : class { ↓void M() { return; }↑ }
                """,
                """
                struct S<T> where T : class { void M()
                {
                    return;
                } }
                """
            );
}

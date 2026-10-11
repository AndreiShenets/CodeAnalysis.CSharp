using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class Tests
{
    [Test]
    public Task No_diagnostic_for_fitting_inline_clauses_regardless_of_constraint_count() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class One<T> where T : class { }
            class Many<T> where T:class,System.IDisposable,new() { }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_single_constraint_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                where T
                    : class
            { }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_separated_name_and_standalone_commas() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                where
                    T
                    : class
                    ,
                    System.IDisposable
                    ,
                    new()
            { }
            """
        );

    [Test]
    public Task Diagnostic_for_independently_discovered_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                ↓where T : class,
            new()↑
            { }
            """
        );

    [Test]
    public Task Diagnostic_absorbs_clause_under_method() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
            {
                ↓void M<T>()
                    where T : class,
            new();↑
            }
            """
        );

    [Test]
    public Task Fix_preserves_authored_name_and_comma_separation_with_flat_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where
                T
                :
                class
                ,
                System.IDisposable
                , new()↑
                { }
                """,
                """
                class C<T>
                    where
                        T
                        : class
                        ,
                        System.IDisposable
                        ,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_leading_colon_joins_across_multiple_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        :


                class↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class
                { }
                """
            );

    [Test]
    public Task Fix_colon_movement_enables_first_constraint_join() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T :

                class↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class
                { }
                """
            );

    [Test]
    public Task Fix_independently_normalizes_multiline_class_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : class,
                System.IDisposable, new()↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class,
                        System.IDisposable,
                        new()
                { }
                """
            );
}

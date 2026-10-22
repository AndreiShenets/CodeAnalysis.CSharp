using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Fix_inline_clause_measuring_full_line_prefix_and_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓class C<
                    T
                > where T : class, System.IDisposable, new() { } // suffix↑
                """,
                """
                class C<
                    T
                >
                    where T
                        : class,
                        System.IDisposable,
                        new() { } // suffix
                """
            );

    [Test]
    public Task Fix_joins_leading_colon_across_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    where T
                        :


                class, new()
                { }↑
                """,
                """
                class C<T>
                    where T
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_multiline_clause_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class,
                System.IDisposable, new()
                { }↑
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

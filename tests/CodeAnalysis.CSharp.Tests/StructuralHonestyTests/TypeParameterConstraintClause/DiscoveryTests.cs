using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

[Skip("All current test classes are temporarily skipped.")]
public class DiscoveryTests
{
    [Test]
    public Task Diagnostic_for_sibling_clauses_under_class() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C<T, U>
                where T : class,
            new()
                where U : class,
            new()
            { }↑
            """
        );

    [Test]
    public Task Fix_sibling_clauses_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                    where T : class,
                new()
                    where U : class,
                new()
                { }↑
                """,
                """
                class C<T, U>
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
    public Task Diagnostic_for_local_function_clause_under_accessor_block_and_class() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C
            {
                int P
                {
                    get
                    {
                        void Local<T>()
                            where T : class,
            new()
                        { }

                        return 0;
                    }
                }
            }↑
            """
        );
}

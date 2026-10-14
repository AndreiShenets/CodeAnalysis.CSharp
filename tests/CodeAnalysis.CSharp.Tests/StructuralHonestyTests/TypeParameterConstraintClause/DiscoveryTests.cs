using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class DiscoveryTests
{
    [Test]
    public Task Diagnostic_for_each_independent_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T, U>
                ↓where T : class,
            new()↑
                ↓where U : class,
            new()↑
            { }
            """
        );

    [Test]
    public Task Fix_independent_sibling_clauses_in_one_document_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T, U>
                    ↓where T : class,
                new()↑
                    ↓where U : class,
                new()↑
                { }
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
    public Task Diagnostic_reports_local_function_clause_without_accessor_block_diagnostic() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int P
                {
                    get
                    {
                        void Local<T>()
                            ↓where T : class,
            new()↑
                        { }

                        return 0;
                    }
                }
            }
            """
        );
}

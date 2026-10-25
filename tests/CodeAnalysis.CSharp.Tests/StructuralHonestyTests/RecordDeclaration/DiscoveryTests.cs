using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class DiscoveryTests
{
    [Test]
    public Task Diagnostic_for_child_violation_in_explicit_record_class() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓record class C<T>
                where T : class,
            new();↑
            """
        );

    [Test]
    public Task Diagnostic_for_nested_record_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓record Outer
            {
                record Inner<T>
            where T : class;
            }↑
            """
        );

    [Test]
    public Task Fix_parent_only_single_clause_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T>
                where T : class;↑
                """,
                """
                record C<T>
                    where T : class;
                """
            );
}

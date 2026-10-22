using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Fix_parent_only_single_clause_section_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T>(T value)
                where T : class
                    { }
                }↑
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

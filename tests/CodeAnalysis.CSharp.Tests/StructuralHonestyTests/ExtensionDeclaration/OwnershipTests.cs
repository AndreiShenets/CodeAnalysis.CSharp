using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class OwnershipTests
{
    [Test]
    public Task Fix_section_and_clauses_preserve_opaque_constraint_interiors_and_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>((T, U) value) where T : System.Collections.Generic.IEnumerable<

                  int /* interior
                 unchanged */
                  > where U : class, new
                  (

                   ) /* final exterior */  { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T
                            : System.Collections.Generic.IEnumerable<

                  int /* interior
                 unchanged */
                  >
                        where U
                            : class,
                            new
                  (

                   ) /* final exterior */  { }
                }
                """
            );

    [Test]
    public Task Fix_section_preserves_documentation_exterior_gaps_and_other_header_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {

                    /// <summary>Exact documentation.</summary>
                    extension

                        <T>

                        (T value) where T : class

                  { }

                    extension(string value) { }
                }↑
                """,
                """
                static class Extensions
                {

                    /// <summary>Exact documentation.</summary>
                    extension

                        <T>

                        (T value)
                        where T : class

                  { }

                    extension(string value) { }
                }
                """
            );
}

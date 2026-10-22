using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class AcceptedLayoutTests
{
    [Test]
    public Task No_diagnostic_for_one_inline_clause_with_multiple_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            static class Extensions
            {
                extension<T>(T value) where T : class, System.IDisposable, new() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_two_inline_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            static class Extensions
            {
                extension<T, U>((T, U) value) where T : class where U : class { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_aligned_expanded_section_and_opaque_property() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            static class Extensions
            {
                extension<T, U>((T, U) value)
                    where T : class
                    where U
                        : class,
                        new()
                {
                    public  bool
            Present   =>   true;
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_unavoidable_constraint_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T
                            : System.IDisposable
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_multiline_final_exterior_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            static class Extensions
            {
                extension<T>(T value) where T : class /* exterior
             unchanged */ { }
            }
            """
        );
}

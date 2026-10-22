using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class AcceptedTests
{
    [Test]
    public Task No_diagnostic_for_inline_section_below_documentation_and_attributes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /// <summary>
            /// Retained documentation.
            /// </summary>
            [System.Obsolete]
            public record R<T> where T : class;


            record S;
            """
        );

    [Test]
    public Task No_diagnostic_for_one_fitting_inline_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record C<T> where T : class;
            """
        );

    [Test]
    public Task No_diagnostic_for_two_fitting_inline_clauses_with_multiple_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record class C<T, U>(int Value) where T : class, new() where U : class, new() { }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_section_with_inline_body_and_exterior_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record C<T, U>
                where T
                    : class,
                    new()
                where U : class /* exterior
                  exact text */ { }
            """
        );

    [Test]
    public Task No_diagnostic_for_unrelated_record_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete]
            public record class
              C
                  <T>
                    (int Value)
                    where T : class

              { }
                 ;
            """
        );

    [Test]
    public Task No_diagnostic_for_record_struct_with_aligned_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record struct S<T>
                where T : class;
            """
        );
}

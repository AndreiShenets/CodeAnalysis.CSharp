using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task Fix_structural_gaps_at_header_and_sibling_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T, U>


                where T : class

                   

                where U : class

                  ;↑
                """,
                """
                record C<T, U>
                    where T : class
                    where U : class

                  ;
                """
            );

    [Test]
    public Task Fix_boundary_comments_preserve_ownership_and_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T, U> // header

                /* first
                  section */ where T : class // first clause

                // second section
                where U : class

                 /* final exterior */ ;↑
                """,
                """
                record C<T, U> // header
                    /* first
                      section */
                    where T : class // first clause
                    // second section
                    where U : class

                 /* final exterior */ ;
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comments_separate_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T, U> /* header
                  exact */ where T : class /* sibling
                 exact */ where U : class;↑
                """,
                """
                record C<T, U> /* header
                  exact */
                    where T : class /* sibling
                 exact */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_directives_and_disabled_text_without_defined_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T, U>

                #if SPECIAL
                    where T :   class

                #else

                where T : class
                #endif

                #region Next

                where U : class

                #endregion
                ;↑
                """,
                """
                record C<T, U>
                #if SPECIAL
                    where T :   class

                #else
                    where T : class
                #endif
                #region Next
                    where U : class

                #endregion
                ;
                """
            );

    [Test]
    public Task Fix_directives_and_disabled_text_with_defined_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("SPECIAL")
            .VerifyAsync(
                """
                ↓record C<T, U>

                #if SPECIAL
                where T : class

                #else
                  where T :   class

                #endif

                #region Next

                where U : class

                #endregion
                ;↑
                """,
                """
                record C<T, U>
                #if SPECIAL
                    where T : class
                #else
                  where T :   class

                #endif
                #region Next
                    where U : class

                #endregion
                ;
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

[Skip("All current test classes are temporarily skipped.")]
public class ConstraintSectionTriviaTests
{
    [Test]
    public Task No_diagnostic_for_inline_section_with_comments_and_multiline_exterior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    T Local<T, U>() /* header */ where T : class, new() /* sibling */ where U : class /* exterior
             exact interior */ =>

            new T()
              ;
                }
            }
            """
        );

    [Test]
    public Task Fix_section_comments_preserve_attachment_and_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>() // header

                /* first */ where T : class /* constraint
                 exact interior */ /* next */ where U : class /* exterior
                 untouched */ { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>() // header
                            /* first */
                            where T : class /* constraint
                 exact interior */ /* next */
                            where U : class /* exterior
                 untouched */ { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_directives_at_header_and_sibling_boundaries_preserve_disabled_text_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>()

                 #if FIRST

                where T : class

                 #else
                  where T  : struct /* inactive first */

                 #endif

                 #if FIRST

                where U : class

                 #else
                  where U  : struct /* inactive sibling */

                 #endif
                        { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                 #if FIRST
                            where T : class
                 #else
                  where T  : struct /* inactive first */

                 #endif
                 #if FIRST
                            where U : class

                 #else
                  where U  : struct /* inactive sibling */

                 #endif
                        { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_directives_at_header_and_sibling_boundaries_preserve_disabled_text_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>()

                 #if FIRST

                where T : class

                 #else
                  where T  : struct /* inactive first */

                 #endif

                 #if FIRST

                where U : class

                 #else
                  where U  : struct /* inactive sibling */

                 #endif
                        { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                 #if FIRST

                where T : class

                 #else
                            where T  : struct /* inactive first */
                 #endif
                 #if FIRST

                where U : class

                 #else
                            where U  : struct /* inactive sibling */

                 #endif
                        { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_structural_section_gaps_preserves_arrow_and_semicolon_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        T Local<T, U>()

                   
                where T : class, new()


                where U : class // final exterior

                   =>

                new T()
                  ;
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        T Local<T, U>()
                            where T : class, new()
                            where U : class // final exterior

                   =>

                new T()
                  ;
                    }
                }
                """
            );

    [Test]
    public Task Fix_section_preserves_opaque_multiline_type_and_constructor_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>() where T : System.Collections.Generic.IEnumerable<
                  int

                 >, new
                /* constructor interior */ (

                  ) where U : class /* final exterior */

                     { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where T
                                : System.Collections.Generic.IEnumerable<
                  int

                 >,
                                new
                /* constructor interior */ (

                  )
                            where U : class /* final exterior */

                     { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_sibling_standalone_comment_moves_with_section_not_previous_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where T
                                : class,
                                new() // first

                 /* sibling
                  detail */ where U : class { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T, U>()
                            where T
                                : class,
                                new() // first
                            /* sibling
                             detail */
                            where U : class { }
                    }
                }
                """
            );
}

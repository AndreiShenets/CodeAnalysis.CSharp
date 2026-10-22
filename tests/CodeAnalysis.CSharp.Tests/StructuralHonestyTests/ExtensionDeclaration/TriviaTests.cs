using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task Fix_one_blank_line_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)

                        where T : class

                        where U : class

                  { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)
                        where T : class
                        where U : class

                  { }
                }
                """
            );

    [Test]
    public Task Fix_multiple_blank_and_whitespace_only_lines_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)

                  	

                where T : class

                	  

                where U : class


                  { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)
                        where T : class
                        where U : class


                  { }
                }
                """
            );

    [Test]
    public Task Fix_trailing_line_comments_at_both_section_boundaries_keep_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)  // receiver

                where T : class   // first clause

                where U : class  // final exterior

                  { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)  // receiver
                        where T : class   // first clause
                        where U : class  // final exterior

                  { }
                }
                """
            );

    [Test]
    public Task Fix_standalone_multiline_comments_at_both_section_boundaries_shift_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)

                /* first
                  detail

                 end */

                where T : class

                /* sibling
                 detail */ /* adjacent */

                where U : class
                    { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)
                        /* first
                          detail

                         end */
                        where T : class
                        /* sibling
                         detail */ /* adjacent */
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_conditional_section_with_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("REFERENCE")
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>((T, U) value)

                 #if REFERENCE

                 where T : class

                 #else
                  where T : struct /* inactive */

                 #endif

                where U : class

                  { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                 #if REFERENCE
                        where T : class
                 #else
                  where T : struct /* inactive */

                 #endif
                        where U : class

                  { }
                }
                """
            );

    [Test]
    public Task Fix_conditional_section_without_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>((T, U) value)

                 #if REFERENCE

                 where T : class

                 #else
                  where T : struct /* inactive */

                 #endif

                where U : class

                  { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                 #if REFERENCE

                 where T : class

                 #else
                        where T : struct /* inactive */
                 #endif
                        where U : class

                  { }
                }
                """
            );

    [Test]
    public Task Fix_configured_eol_preserves_exact_directive_terminators_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓static class Extensions\n{\n    extension<T, U>((T, U) value)\n\n \t#region Constraints  \rwhere T : class\n\n \t#endregion  \nwhere U : class\n  { }\n}↑",
                "static class Extensions\n{\n    extension<T, U>((T, U) value)\r\n \t#region Constraints  \r        where T : class\r\n \t#endregion  \n        where U : class\n  { }\n}"
            );

    [Test]
    public Task Fix_trailing_multiline_comment_sequences_preserve_interiors_and_separate_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T, U>((T, U) value) /* receiver
                  exact */ /* next */ where T : class /* clause
                 unchanged */ /* last */ where U : class /* exterior
                   untouched */ { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value) /* receiver
                  exact */ /* next */
                        where T : class /* clause
                 unchanged */ /* last */
                        where U : class /* exterior
                   untouched */ { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_boundary_block_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            static class Extensions
            {
                extension<T, U>((T, U) value) /* receiver */ where T : class /* first */ where U : class { }
            }
            """
        );
}

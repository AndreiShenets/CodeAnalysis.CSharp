using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class TriviaTests
{
    [Test]
    public Task Fix_one_blank_line_at_every_direct_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where

                T

                :

                class

                ,

                System.IDisposable

                ,

                new()↑
                { }
                """,
                """
                class C<T>
                    where
                        T
                        : class
                        ,
                        System.IDisposable
                        ,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_multiple_blank_lines_at_every_direct_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where


                T


                :


                class


                ,


                System.IDisposable


                ,


                new()↑
                { }
                """,
                """
                class C<T>
                    where
                        T
                        : class
                        ,
                        System.IDisposable
                        ,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_whitespace_only_lines_at_every_direct_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where
                 	
                T
                 	
                :
                 	
                class
                 	
                ,
                 	
                System.IDisposable
                 	
                ,
                 	
                new()↑
                { }
                """,
                """
                class C<T>
                    where
                        T
                        : class
                        ,
                        System.IDisposable
                        ,
                        new()
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_block_comments_at_every_owned_boundary() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                where /* name */ T /* colon */ : /* first */ class /* comma */ , /* next */ new()
            { }
            """
        );

    [Test]
    public Task Fix_line_comments_at_every_owned_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where // keyword
                T // name
                : // colon
                class // constraint
                , // comma
                new()↑
                { }
                """,
                """
                class C<T>
                    where // keyword
                        T // name
                        : // colon
                        class // constraint
                        , // comma
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comments_at_every_direct_boundary_keep_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where /* keyword
                 exact */ T /* name
                  exact */ : /* colon
                exact */ class /* constraint
                 exact */ , /* comma
                exact */ new()↑
                { }
                """,
                """
                class C<T>
                    where /* keyword
                 exact */
                        T /* name
                  exact */
                        : /* colon
                exact */
                        class /* constraint
                 exact */
                        , /* comma
                exact */
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comments_at_every_boundary_and_guarded_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where

                /* name */ T
                /* colon */ :

                /* first */ class
                /* comma */ , /* next */

                new()↑
                { }
                """,
                """
                class C<T>
                    where
                        /* name */
                        T
                        /* colon */
                        :
                        /* first */
                        class
                        /* comma */
                        , /* next */
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_guarded_first_constraint_sharing_multiline_comment_final_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        : /* first
                 unchanged */ /* next */ // last

                class, new()↑
                { }
                """,
                """
                class C<T>
                    where T
                        : /* first
                 unchanged */ /* next */ // last
                        class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_guarded_code_sharing_final_line_moves_below_at_flat_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        : /* first
                exact */ /* second */ class↑
                { }
                """,
                """
                class C<T>
                    where T
                        : /* first
                exact */ /* second */
                        class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_single_line_guard_after_leading_colon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                where T
                    : /* guard */ class
            { }
            """
        );

    [Test]
    public Task Fix_single_line_block_comment_protects_first_constraint_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        : /* guard */

                class↑
                { }
                """,
                """
                class C<T>
                    where T
                        : /* guard */
                        class
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comment_sequence_positive_delta_and_internal_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        :
                /* first */ /* second
                  text

                end */ /* next
                 deeper */ class↑
                { }
                """,
                """
                class C<T>
                    where T
                        :
                        /* first */ /* second
                          text

                        end */ /* next
                         deeper */
                        class
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comment_negative_delta_saturates_at_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        :
                            /* first
                  shallow
                             deep */
                            class↑
                { }
                """,
                """
                class C<T>
                    where T
                        :
                        /* first
                shallow
                         deep */
                        class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_comment_with_irregular_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                where T
                    :
                    /* guard
             irregular
             	text */
                    class
            { }
            """
        );

    [Test]
    public Task Fix_directives_at_every_direct_boundary_preserves_text_and_removes_adjacent_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where

                 #pragma warning disable CS0618

                T
                #nullable enable

                :
                #region First

                class
                #endregion

                ,
                #pragma warning restore CS0618

                new()↑
                { }
                """,
                """
                class C<T>
                    where
                 #pragma warning disable CS0618
                        T
                #nullable enable
                        :
                #region First
                        class
                #endregion
                        ,
                #pragma warning restore CS0618
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_conditional_first_constraint_with_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("REFERENCE")
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        :
                #if REFERENCE

                class

                #else
                 struct  /* disabled */

                #endif
                , new()↑
                { }
                """,
                """
                class C<T>
                    where T
                        :
                #if REFERENCE
                        class
                #else
                 struct  /* disabled */

                #endif
                        ,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_conditional_first_constraint_without_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        :
                #if FIRST

                 System.IDisposable /* disabled */

                #else
                System.IComparable

                #endif
                , new()↑
                { }
                """,
                """
                class C<T>
                    where T
                        :
                #if FIRST

                 System.IDisposable /* disabled */

                #else
                        System.IComparable
                #endif
                        ,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_configured_eol_keeps_directive_endings_and_comment_interiors_exact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "class C<T>\r\n    ↓where T\r\n        :\r\n\r\n #pragma warning disable CS0618  \r\n\r\n/* guard\r  text\n end */ class,\r\nnew()↑\r\n{ }",
                "class C<T>\r\n    where T\n        :\n #pragma warning disable CS0618  \r\n        /* guard\r          text\n         end */\n        class,\n        new()\r\n{ }"
            );
}

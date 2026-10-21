using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class OmittedTests
{
    [Test]
    public Task No_diagnostic_for_canonical_protected_multiline_omitted_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Type type = typeof(System.Tuple< // slots
                    /* first */
                    , // first
                    /* second */
                    ,
                /* closer */
                >);
            }
            """
        );

    [Test]
    public Task Fix_comma_free_opener_comment_does_not_introduce_an_entry_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple< // slot


                >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple< // slot
                    >);
                }
                """
            );

    [Test]
    public Task Fix_final_comma_trailing_multiline_comment_stays_attached() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple<, /* final
                 exact interior */ >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<
                        , /* final
                 exact interior */
                    >);
                }
                """
            );

    [Test]
    public Task Fix_composes_omitted_interior_collapse_with_generic_opener_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple

                    <
                ,
                    >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<,>);
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_compact_omitted_list_exceeding_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<,,>);
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_protected_compact_omitted_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Type type = typeof(System.Tuple< /* first */ , /* second */ >);
            }
            """
        );

    [Test]
    public Task Fix_collapses_comma_free_omitted_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple<

                    >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<>);
                }
                """
            );

    [Test]
    public Task Fix_preserves_inline_spacing_while_collapsing_other_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple< ,

                     , >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple< ,, >);
                }
                """
            );

    [Test]
    public Task Fix_protected_omitted_list_chops_commas_without_phantom_entries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple<, // slot

                ,>);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<
                        , // slot
                        ,
                    >);
                }
                """
            );

    [Test]
    public Task Fix_opener_trailing_comment_guards_the_complete_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple<  // slots

                ,,>);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<  // slots
                        ,
                        ,
                    >);
                }
                """
            );

    [Test]
    public Task Fix_standalone_comma_comments_and_closing_comment_use_distinct_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple<

                /* first */ ,

                /* second */ ,

                /* closer */ >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<
                        /* first */
                        ,
                        /* second */
                        ,
                    /* closer */
                    >);
                }
                """
            );

    [Test]
    public Task Fix_comma_free_protected_list_places_comment_at_closer_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple<

                /* closer */ >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<
                    /* closer */
                    >);
                }
                """
            );

    [Test]
    public Task Fix_multiline_opener_comment_preserves_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple< /* slots
                 exact interior */ ,>);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple< /* slots
                 exact interior */
                        ,
                    >);
                }
                """
            );

    [Test]
    public Task Fix_directive_protects_whole_omitted_interior_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    System.Type type = typeof(System.Tuple<\n\n \t#if FIRST  \r\n ,\n  #else \r disabled\n\n #endif \r\n ,>);\n}↑",
                "class C\n{\n    System.Type type = typeof(System.Tuple<\n \t#if FIRST  \r\n        ,\n  #else \r disabled\n\n #endif \r\n        ,\n    >);\n}"
            );

    [Test]
    public Task Fix_directive_protects_whole_omitted_interior_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\n{\n    System.Type type = typeof(System.Tuple<\n\n \t#if FIRST  \r\n disabled\n\n  #else \r ,\n #endif \r\n ,>);\n}↑",
                "class C\n{\n    System.Type type = typeof(System.Tuple<\r\n \t#if FIRST  \r\n disabled\n\n  #else \r        ,\r\n #endif \r\n        ,\r\n    >);\n}"
            );

    [Test]
    public Task Fix_collapses_unprotected_omitted_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple<

                     ,

                     ,
                    >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple<,,>);
                }
                """
            );
}

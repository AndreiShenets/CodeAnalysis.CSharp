using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

public class OwnershipTests
{
    [Test]
    public Task Fix_nested_generic_lists_compose_preserving_parent_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                  /* before */ delegate

                 ref
                readonly
                System.Collections.Generic.Dictionary<
                 string,
                        System.Collections.Generic.List<
                 int
                    >
                 >

                 D()
                  /* after */ ;
                }↑
                """,
                """
                class C
                {
                  /* before */ delegate

                 ref
                        readonly
                        System.Collections.Generic.Dictionary<
                            string,
                            System.Collections.Generic.List<
                                int
                            >
                        >

                 D()
                  /* after */ ;
                }
                """
            );

    [Test]
    public Task Fix_tuple_start_preserves_multiline_element_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref
                (
                 int first,
                         string /* tuple
                 interior */ second
                 ) D();
                }↑
                """,
                """
                class C
                {
                    delegate ref
                        (
                 int first,
                         string /* tuple
                 interior */ second
                 ) D();
                }
                """
            );

    [Test]
    public Task Fix_qualified_type_start_preserves_multiline_qualification_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref readonly
                System
                 . /* qualification
                   interior */ Int32 D();
                }↑
                """,
                """
                class C
                {
                    delegate ref readonly
                        System
                 . /* qualification
                   interior */ Int32 D();
                }
                """
            );

    [Test]
    public Task Fix_array_type_start_preserves_multiple_rank_specifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref
                int
                 [
                      , /* rank */
                 ]
                 [
                       ] D();
                }↑
                """,
                """
                class C
                {
                    delegate ref
                        int
                 [
                      , /* rank */
                 ]
                 [
                       ] D();
                }
                """
            );

    [Test]
    public Task Fix_nullable_type_start_preserves_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref
                readonly
                int /* nullable
                 interior */
                  ? D();
                }↑
                """,
                """
                class C
                {
                    delegate ref
                        readonly
                        int /* nullable
                 interior */
                  ? D();
                }
                """
            );

    [Test]
    public Task Fix_inline_multiline_generic_type_exceeding_width_keeps_ref_keywords_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                ↓delegate ref readonly System.Collections.Generic.List<
                  int
                 > D();↑
                """,
                """
                delegate ref readonly System.Collections.Generic.List<
                    int
                > D();
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_multiline_tuple_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref (
              int first,
             int second) D();
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_multiline_qualified_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref readonly System
             . Int32 D();
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_multiline_array_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref int
             [
                  ,
             ] D();
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_multiline_nullable_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref readonly int
              ? D();
            """
        );

    [Test]
    public Task Fix_ref_and_type_argument_eols_preserve_exterior_eols() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    delegate\r\n ref\r\nreadonly\r\nSystem.Collections.Generic.List<\r\n int\r\n >\r\n D();\r\n}↑",
                "class C\r\n{\r\n    delegate\r\n ref\n        readonly\n        System.Collections.Generic.List<\n            int\n        >\r\n D();\r\n}"
            );

    [Test]
    public Task Fix_generic_type_start_and_list_preserve_standalone_comment_contents() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref
                readonly
                System.Collections.Generic.Dictionary<
                 string,

                   /* argument
                 unchanged */ int
                > D();
                }↑
                """,
                """
                class C
                {
                    delegate ref
                        readonly
                        System.Collections.Generic.Dictionary<
                            string,
                            /* argument
                          unchanged */
                            int
                        > D();
                }
                """
            );

    [Test]
    public Task Fix_tuple_type_start_preserves_irregular_delegated_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref readonly
                (
                 int first,

                   int second
                ) D();
                }↑
                """,
                """
                class C
                {
                    delegate ref readonly
                        (
                 int first,

                   int second
                ) D();
                }
                """
            );

    [Test]
    public Task Fix_qualified_type_start_preserves_name_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref
                System

                 . /* qualification */ String D();
                }↑
                """,
                """
                class C
                {
                    delegate ref
                        System

                 . /* qualification */ String D();
                }
                """
            );

    [Test]
    public Task Fix_array_type_start_preserves_rank_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref readonly
                int[
                 /* rank */ ,

                ] D();
                }↑
                """,
                """
                class C
                {
                    delegate ref readonly
                        int[
                 /* rank */ ,

                ] D();
                }
                """
            );

    [Test]
    public Task Fix_nullable_type_start_preserves_child_boundary_and_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    delegate ref
                int

                  /* nullable
                 unchanged */ ? D();
                }↑
                """,
                """
                class C
                {
                    delegate ref
                        int

                  /* nullable
                 unchanged */ ? D();
                }
                """
            );

    [Test]
    public Task Fix_generic_type_start_preserves_delegated_directives_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓class C\n{\n    delegate ref\nSystem.Collections.Generic.Dictionary<\n \t#if FIRST  \r\n int,\n  #else \r disabled\n\n #endif \r\n string> D();\n}↑",
                "class C\n{\n    delegate ref\n        System.Collections.Generic.Dictionary<\n \t#if FIRST  \r\n            int,\n  #else \r disabled\n\n #endif \r\n            string\n        > D();\n}"
            );

    [Test]
    public Task Fix_generic_type_start_preserves_delegated_directives_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓class C\n{\n    delegate ref readonly\nSystem.Collections.Generic.Dictionary<\n \t#if FIRST  \r\n disabled\n\n  #else \r int,\n #endif \r\n string> D();\n}↑",
                "class C\n{\n    delegate ref readonly\r\n        System.Collections.Generic.Dictionary<\r\n \t#if FIRST  \r\n disabled\n\n  #else \r            int,\r\n #endif \r\n            string\r\n        > D();\n}"
            );
}

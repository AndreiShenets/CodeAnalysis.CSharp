using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class BoundaryTests
{
    [Test]
    public Task Fix_mixed_comment_indentation_renders_tabs_with_space_remainder() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple<
                 	/* first
                 	 part
                 end */ int> value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple<
                		/* first
                		 part
                	end */
                		int
                	> value;
                }
                """
            );

    [Test]
    public Task Fix_comment_deindentation_saturates_at_column_zero() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<
                            /* first
                 saturates
                               last */ int> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        /* first
                saturates
                           last */
                        int
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_comment_shift_preserves_exact_mixed_internal_endings_and_nonleading_tabs() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    System.Tuple<\n  /* first\r\n second\r\n\r \t\r   text\tkept\n end */ int> value;\n}↑",
                "class C\n{\n    System.Tuple<\n        /* first\r\n       second\r\n\r \t\r         text\tkept\n       end */\n        int\n    > value;\n}"
            );

    [Test]
    public Task Fix_equal_visual_comment_indent_corrects_exterior_style_only() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple<
                        /* first
                   exact interior */ int> value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple<
                		/* first
                   exact interior */
                		int
                	> value;
                }
                """
            );

    [Test]
    public Task Fix_standalone_comma_retains_trailing_comment_and_separates_next_entry() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int

                , /* comma */ string> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int
                        , /* comma */
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_structural_gaps_at_opener_entries_standalone_comma_and_closer() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<


                int

                  	
                ,

                string


                > value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int
                        ,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_preserves_opener_and_entry_trailing_comments() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<  /* opener */ int, /* first */
                string // last
                > value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<  /* opener */
                        int, /* first */
                        string // last
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_standalone_comments_precede_entries_commas_and_closer() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<

                /* first */ int

                /* comma */ ,

                /* second */ string

                /* closer */ > value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        /* first */
                        int
                        /* comma */
                        ,
                        /* second */
                        string
                    /* closer */
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_comment_only_physical_break_triggers_list_shape() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int /* exact
                 comment */, string> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int /* exact
                 comment */,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_standalone_comment_shift_preserves_internal_blank_lines() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<
                  /* first
                 second

                    last */ /* adjacent
                   same sequence */ int,
                string> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        /* first
                       second

                          last */ /* adjacent
                         same sequence */
                        int,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_owned_indentation_uses_tabs_with_nondefault_size() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple<
                    int,
                    string
                  > value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple<
                		int,
                		string
                	> value;
                }
                """
            );

    [Test]
    public Task Fix_owned_eols_preserves_delegated_and_exterior_endings() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\r\n{\r\n    System.Tuple<System.Collections.Generic.List<\r\n int\r\n >,\r\nstring> value;\r\n}↑",
                "class C\r\n{\r\n    System.Tuple<\r        System.Collections.Generic.List<\r\n int\r\n >,\r        string\r    > value;\r\n}"
            );

    [Test]
    public Task Fix_directives_and_disabled_text_preserved_with_symbol() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    System.Tuple<\n\n \t#if FIRST  \r\n int,\n  #else \r disabled\n\n #endif \r\n string> value;\n}↑",
                "class C\n{\n    System.Tuple<\n \t#if FIRST  \r\n        int,\n  #else \r disabled\n\n #endif \r\n        string\n    > value;\n}"
            );

    [Test]
    public Task Fix_directives_and_disabled_text_preserved_without_symbol() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\n{\n    System.Tuple<\n\n \t#if FIRST  \r\n disabled\n\n  #else \r int,\n #endif \r\n string> value;\n}↑",
                "class C\n{\n    System.Tuple<\r\n \t#if FIRST  \r\n disabled\n\n  #else \r        int,\r\n #endif \r\n        string\r\n    > value;\n}"
            );
}

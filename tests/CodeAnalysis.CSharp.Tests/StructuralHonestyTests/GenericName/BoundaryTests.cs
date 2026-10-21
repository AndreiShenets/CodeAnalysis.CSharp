using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GenericName;

public class BoundaryTests
{
    [Test]
    public Task Fix_line_comment_guards_opener_at_name_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple  // result


                <int> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple  // result
                        <int> value;
                }
                """
            );

    [Test]
    public Task Fix_standalone_guard_and_opener_use_same_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple

                /* arguments */ <int> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple
                        /* arguments */
                        <int> value;
                }
                """
            );

    [Test]
    public Task Fix_trailing_multiline_guard_separates_opener_below_final_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple /* exact
                 trailing */ /* adjacent */ <int> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple /* exact
                 trailing */ /* adjacent */
                        <int> value;
                }
                """
            );

    [Test]
    public Task Fix_leading_multiline_guard_shifts_comment_sequence_then_separates_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple
                  /* arguments
                 continued

                    end */ /* adjacent
                   end */ <int> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple
                        /* arguments
                       continued

                          end */ /* adjacent
                         end */
                        <int> value;
                }
                """
            );

    [Test]
    public Task Fix_protected_opener_below_already_continued_return_type_uses_n_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                        System.Tuple // result
                <int> M() { return null; }
                }↑
                """,
                """
                class C
                {
                    public
                        System.Tuple // result
                            <int> M()
                    {
                        return null;
                    }
                }
                """
            );

    [Test]
    public Task Fix_nested_generic_entry_opener_uses_entry_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<
                        System.Tuple // nested
                <int>
                    > value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        System.Tuple // nested
                            <int>
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_attachment_and_child_list_preserve_documentation_and_sibling_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /// <summary>Exact.</summary>
                    [System.Obsolete]
                     System.Tuple

                   <int,
                 /* delegated
                 exact */ string
                    >  /* exterior */ value;


                  int sibling;
                }↑
                """,
                """
                class C
                {
                    /// <summary>Exact.</summary>
                    [System.Obsolete]
                    System.Tuple<
                        int,
                        /* delegated
                        exact */
                        string
                    >  /* exterior */ value;


                  int sibling;
                }
                """
            );

    [Test]
    public Task Fix_attachment_is_independent_of_protected_omitted_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type type = typeof(System.Tuple

                < /* protected */
                 ,
                >);
                }↑
                """,
                """
                class C
                {
                    System.Type type = typeof(System.Tuple< /* protected */
                        ,
                    >);
                }
                """
            );

    [Test]
    public Task Fix_guarded_boundary_tabs_with_nondefault_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple // guarded
                    <int> value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple // guarded
                		<int> value;
                }
                """
            );

    [Test]
    public Task Fix_composed_name_and_list_eols_preserve_exterior_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    System.Tuple // guarded\r\n<int,\r\n string> value;\r\n}↑",
                "class C\r\n{\r\n    System.Tuple // guarded\n        <\n            int,\n            string\n        > value;\r\n}"
            );

    [Test]
    public Task Fix_directive_guard_and_disabled_text_preserved_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    System.Tuple\n\n \t#if FIRST  \r\n /* guard */\n  #else \r disabled\n\n #endif \r\n <int> value;\n}↑",
                "class C\n{\n    System.Tuple\n \t#if FIRST  \r\n        /* guard */\n  #else \r disabled\n\n #endif \r\n        <int> value;\n}"
            );

    [Test]
    public Task Fix_directive_guard_and_disabled_text_preserved_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\n{\n    System.Tuple\n\n \t#if FIRST  \r\n disabled\n\n  #else \r /* guard */\n #endif \r\n <int> value;\n}↑",
                "class C\n{\n    System.Tuple\r \t#if FIRST  \r\n disabled\n\n  #else \r        /* guard */\r #endif \r\n        <int> value;\n}"
            );
}

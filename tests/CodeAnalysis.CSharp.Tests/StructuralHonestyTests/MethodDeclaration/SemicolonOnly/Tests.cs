using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.SemicolonOnly;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Diagnostic_for_semicolon_on_trailing_multiline_comment_final_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓interface I
            {
                void M() /* header
             unchanged */;
            }↑
            """
        );

    [Test]
    public Task No_diagnostic_for_semicolon_below_trailing_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract void M() /* header
             unchanged */
                ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_single_line_comment_and_trailing_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
            {
                [System.Obsolete] void M() /* header */  ; /* trailing
             unchanged */
            }
            """
        );

    [Test]
    public Task Fix_separates_semicolon_after_nested_wrapped_header_constraint_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class Outer
                {
                    interface I
                    {
                        void
                            M<T>()
                                where T : class /* constraint
                 unchanged */;
                    }
                }↑
                """,
                """
                class Outer
                {
                    interface I
                    {
                        void
                            M<T>()
                                where T : class /* constraint
                 unchanged */
                        ;
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_semicolon_below_nested_wrapped_header_constraint_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Outer
            {
                interface I
                {
                    void
                        M<T>()
                            where T : class /* constraint
             unchanged */
                    ;
                }
            }
            """
        );

    [Test]
    public Task Fix_separates_extern_semicolon_and_inline_attribute() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Runtime.InteropServices.DllImport("native")] static extern int M() /* header
                 unchanged */;
                }↑
                """,
                """
                class C
                {
                    [System.Runtime.InteropServices.DllImport("native")]
                    static extern int M() /* header
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_extern_semicolon_below_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Runtime.InteropServices.DllImport("native")]
                static extern int M() /* header
             unchanged */
                ;
            }
            """
        );

    [Test]
    public Task Fix_separates_partial_semicolon_from_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓partial class C
                {
                    partial void M() /* header
                 unchanged */;
                }↑
                """,
                """
                partial class C
                {
                    partial void M() /* header
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_partial_semicolon_below_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            partial class C
            {
                partial void M() /* header
             unchanged */
                ;
            }
            """
        );

    [Test]
    public Task Fix_separates_attribute_when_standalone_semicolon_is_only_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                    [System.Obsolete] void M()
                    ;
                }↑
                """,
                """
                interface I
                {
                    [System.Obsolete]
                    void M()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_separates_semicolon_at_nested_tab_baseline_and_aligns_standalone_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	interface I
                	{
                		void M() /* header
                  	 unchanged */

                			/* terminator
                			  explanation */;
                	}
                }↑
                """,
                """
                class Outer
                {
                	interface I
                	{
                		void M() /* header
                  	 unchanged */
                		/* terminator
                			explanation */
                		;
                	}
                }
                """
            );

    [Test]
    public Task Fix_separates_semicolon_from_constraint_comment_using_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓interface I
                {
                	void M<T>()
                		where T : class /* constraint
                 unchanged */;
                }↑
                """,
                """
                interface I
                {
                	void M<T>()
                		where T : class /* constraint
                 unchanged */
                	;
                }
                """
            );

    [Test]
    public Task Fix_separates_semicolon_at_nested_custom_space_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                  abstract class C
                  {
                    public abstract void M() /* header
                 unchanged */;
                  }
                }↑
                """,
                """
                class Outer
                {
                  abstract class C
                  {
                    public abstract void M() /* header
                 unchanged */
                    ;
                  }
                }
                """
            );

    [Test]
    public Task Fix_separates_semicolon_from_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract void M() /* explanation
                 unchanged */ ;
                }↑
                """,
                """
                abstract class C
                {
                    public abstract void M() /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_flat_abstract_header_and_declaration_baseline_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public
                    abstract
                    int
                    M()
                ;
            }
            """
        );

    [Test]
    public Task Fix_interface_header_without_modifiers_and_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                 int

                            M()


                        ;
                }↑
                """,
                """
                interface I
                {
                    int
                        M()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_partial_header_gaps_and_indentation_preserves_detached_parameter_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓partial class C
                {
                    partial

                void
                  	
                M

                            ()

                            ;
                }↑
                """,
                """
                partial class C
                {
                    partial
                        void
                        M
                        ()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_extern_attribute_separation_and_header_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Runtime.InteropServices.DllImport("native")] public

                static
                extern
                int M()
                            ;
                }↑
                """,
                """
                class C
                {
                    [System.Runtime.InteropServices.DllImport("native")]
                    public
                        static
                        extern
                        int M()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_separates_attribute_after_constraint_count_makes_header_multiline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                    [System.Obsolete] void M<T, U, V>() where T : class where U : class where V : class;
                }↑
                """,
                """
                interface I
                {
                    [System.Obsolete]
                    void M<T, U, V>()
                        where T : class
                        where U : class
                        where V : class;
                }
                """
            );

    [Test]
    public Task Fix_multiline_attribute_preserves_exterior_trivia_and_inline_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {


                    /// <summary>
                    /// Keeps its documentation.
                    /// </summary>
                    [System.Obsolete(/* attribute
                       unchanged */ "Old API")] int M(); /* trailing
                 unchanged */


                    int N();
                }↑
                """,
                """
                interface I
                {


                    /// <summary>
                    /// Keeps its documentation.
                    /// </summary>
                    [
                        System.Obsolete(/* attribute
                       unchanged */ "Old API")
                    ]
                    int M(); /* trailing
                 unchanged */


                    int N();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_one_or_two_inline_constraint_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
            {
                void M<T>() where T : class, System.IDisposable, new();
                void N<T, U>() where T : class where U : struct;
            }
            """
        );

    [Test]
    public Task Fix_expands_constraints_below_continued_name_and_keeps_semicolon_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract int
                        M<T, U>() where T : class where U : class

                                ;
                }↑
                """,
                """
                abstract class C
                {
                    public abstract int
                        M<T, U>()
                            where T : class
                            where U : class
                    ;
                }
                """
            );

    [Test]
    public Task Fix_expands_mixed_constraint_section_and_retains_inline_last_constraint_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                    void M<T, U>() where T:class,new()

                where U : class  ;
                }↑
                """,
                """
                interface I
                {
                    void M<T, U>()
                        where T:class,new()
                        where U : class  ;
                }
                """
            );

    [Test]
    public Task Fix_preserves_comment_barrier_before_detached_parameter_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                    void M // name

                /* parameters */
                ()
                            ;
                }↑
                """,
                """
                interface I
                {
                    void M // name
                        /* parameters */
                        ()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_aligns_guarding_multiline_comment_and_preserves_header_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract
                int M() // header

                /* terminator

                  explanation */

                            ; /* trailing
                 unchanged */
                }↑
                """,
                """
                abstract class C
                {
                    public abstract
                        int M() // header
                    /* terminator

                      explanation */
                    ; /* trailing
                 unchanged */
                }
                """
            );

    [Test]
    public Task Fix_preserves_trailing_multiline_comment_before_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                    int M() /* header
                 unchanged */

                            ;
                }↑
                """,
                """
                interface I
                {
                    int M() /* header
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_uses_configured_eols_without_changing_directive_terminators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface I\n{\n    int M()\r\n\r\n  #pragma warning disable CS0618  \r\n\r\n            ;\n}↑",
                "interface I\n{\n    int M()\n  #pragma warning disable CS0618  \r\n    ;\n}"
            );

    [Test]
    public Task Fix_uses_nested_tab_declaration_baseline_for_guarding_comment_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	interface I
                	{
                		int
                			M()

                			/* terminator
                			  explanation */
                			;
                	}
                }↑
                """,
                """
                class Outer
                {
                	interface I
                	{
                		int
                			M()
                		/* terminator
                			explanation */
                		;
                	}
                }
                """
            );

    [Test]
    public Task Fix_parameter_chopping_satisfies_width_before_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract void Method(int first, int second);
                }↑
                """,
                """
                abstract class C
                {
                    public abstract void Method(
                        int first,
                        int second
                    );
                }
                """
            );

    [Test]
    public Task Fix_moves_name_then_return_type_when_empty_parameters_cannot_reduce_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract int MethodWithAVeryLongName();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract
                        int
                        MethodWithAVeryLongName();
                }
                """
            );
}

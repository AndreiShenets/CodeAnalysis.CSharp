using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.Header;

public class Tests
{
    [Test]
    public Task No_diagnostic_when_neighboring_member_exceeds_width_but_method_parameters_fit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value) { } int extraordinarilyLongField;
                }
                """
            );

    [Test]
    public Task Fix_name_width_movement_preserves_multiline_ref_parameter_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void Method(
                 ref
                  int value
                 ) { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        Method(
                            ref
                  int value
                        )
                    { }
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
                ↓class C
                {
                    public static void Method(int first, int second) { }
                }↑
                """,
                """
                class C
                {
                    public static void Method(
                        int first,
                        int second
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_shifts_leading_multiline_comment_immediately_after_directive() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
            #region Members
            /* exterior
              nested */
            void M() { }
            #endregion
            }↑
            """,
            """
            class C
            {
            #region Members
                /* exterior
                  nested */
                void M() { }
            #endregion
            }
            """
        );

    [Test]
    public Task Fix_shifts_leading_multiline_comment_immediately_after_documentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                /// <summary>Keep documentation.</summary>
            /* exterior
              nested */
            void M() { }
            }↑
            """,
            """
            class C
            {
                /// <summary>Keep documentation.</summary>
                /* exterior
                  nested */
                void M() { }
            }
            """
        );

    [Test]
    public Task Fix_shifts_nested_header_comment_sequence_with_relative_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class Outer
            {
                class Inner
                {
                    public
                /* first */ /* result
                  nested
                end */ /* next
                    deeper */
                static int M() => 0;
                }
            }↑
            """,
            """
            class Outer
            {
                class Inner
                {
                    public
                        /* first */ /* result
                          nested
                        end */ /* next
                            deeper */
                        static int M() =>
                        0;
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_correctly_indented_leading_comment_with_irregular_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /* exterior
             irregular
            	 nested */
                void M() { }
            }
            """
        );

    [Test]
    public Task Fix_shifts_declaration_leading_comment_and_preserves_exterior_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {


            /* exterior
              keep exactly

            	keep tabs too */ public void M() { }


                int N() => 0;
            }↑
            """,
            """
            class C
            {


                /* exterior
                  keep exactly

                    keep tabs too */
                public void M() { }


                int N() => 0;
            }
            """
        );

    [Test]
    public Task Fix_shifts_declaration_leading_comment_with_tab_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                 /* exterior
                   keep spaces
                	 keep mixed */
                 public int M() => 0;
                }↑
                """,
                """
                class C
                {
                	/* exterior
                	  keep spaces
                		keep mixed */
                	public int M() => 0;
                }
                """
            );

    [Test]
    public Task Fix_preserves_mixed_line_endings_inside_declaration_leading_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n/* exterior\r\n  keep\r\t interior */ void M() { }\n}↑",
                "class C\n{\n    /* exterior\r\n      keep\r         interior */\n    void M() { }\n}"
            );

    [Test]
    public Task No_diagnostic_for_authored_break_after_explicit_interface_specifier() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C : System.IDisposable
            {
                void System.IDisposable.
                    Dispose()
                { }
            }
            """
        );

    [Test]
    public Task Fix_indentation_preserves_inline_header_and_comment_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public   /* access */	static
            void   M  <T> /* types */  ()  {  }
            }↑
            """,
            """
            class C
            {
                public   /* access */	static
                    void   M  <T> /* types */  ()
                {  }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_header_without_modifiers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_flat_header_continuations() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    static
                    void
                    M
                    <T, U>
                    (T first, U second)
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_components_sharing_continuation_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    static void M<T>()
                        where T : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_modifier_continuation_is_under_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public
            static void M()
                { }
            }↑
            """,
            """
            class C
            {
                public
                    static void M()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_return_type_continuation_is_over_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public static
                            void M()
                { }
            }↑
            """,
            """
            class C
            {
                public static
                    void M()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_method_name_continuation_is_under_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void
            M()
                { }
            }↑
            """,
            """
            class C
            {
                void
                    M()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_explicit_interface_specifier_continuation_is_under_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void
            System.IDisposable.Dispose()
                { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void
                    System.IDisposable.Dispose()
                { }
            }
            """
        );

    [Test]
    public Task Fix_indents_explicit_interface_method_name_without_joining_authored_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void System.IDisposable.
                            Dispose()
                { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void System.IDisposable.
                    Dispose()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_detached_type_parameter_list_is_under_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M
            <T>()
                { }
            }↑
            """,
            """
            class C
            {
                void M
                    <T>()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_detached_nongeneric_parameter_list_is_over_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M
                            ()
                { }
            }↑
            """,
            """
            class C
            {
                void M
                    ()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_detached_generic_parameter_list_is_under_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T>
            (T value)
                { }
            }↑
            """,
            """
            class C
            {
                void M<T>
                    (T value)
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_constraints_are_not_one_level_below_continued_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void
                    M<T, U>()
                    where T : class
                            where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void
                    M<T, U>()
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_constraints_follow_detached_parameters_but_name_is_on_first_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T>
                    (T value)
                        where T : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T>
                    (T value)
                    where T : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_constraint_section_has_mixed_inline_and_newlined_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U, V>() where T : class
                    where U : class where V : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U, V>()
                    where T : class
                    where U : class
                    where V : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_all_header_boundaries_have_one_blank_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public

                    static

                    void

                    M

                    <T, U>

                    (T first, U second)

                        where T : class

                        where U : class
                { }
            }↑
            """,
            """
            class C
            {
                public
                    static
                    void
                    M
                    <T, U>
                    (T first, U second)
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_two_constraint_clauses_share_authored_continuation_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static void M<T, T1>(T param1, T1 param2)
                    where T : class where T1 : class
                { }
            }↑
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T1 param2)
                    where T : class
                    where T1 : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_only_second_of_two_constraint_clauses_starts_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U>() where T : class
                    where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U>()
                    where T : class
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_multiline_modifiers_require_single_constraint_clause_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public
                    static void M<T>() where T : class
                { }
            }↑
            """,
            """
            class C
            {
                public
                    static void M<T>()
                        where T : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_continued_method_name_requires_two_constraint_clauses_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static void
                    M<T, U>() where T : class where U : class
                { }
            }↑
            """,
            """
            class C
            {
                private static void
                    M<T, U>()
                        where T : class
                        where U : class
                { }
            }
            """
        );

    // ToDo: Parameter list rules
    [Test]
    public Task Fix_composed_multiline_list_expands_constraints_and_preserves_parameter_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T, U>(
                 T first,

                  U second
                ) where T : class where U : class
                    { }
                }↑
                """,
                """
                class C
                {
                    void M<T, U>(
                        T first,
                        U second
                    )
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_three_inline_constraint_clauses_fit_within_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U, V>() where T : class where U : class where V : class {}
            }↑
            """,
            """
            class C
            {
                void M<T, U, V>()
                    where T : class
                    where U : class
                    where V : class
                {}
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_one_inline_clause_with_three_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M<T>() where T : class, System.IDisposable, new() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_two_inline_clauses_with_multiple_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M<T, U>() where T : class, System.IDisposable, new() where U : struct { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_three_type_parameters_with_only_two_constraint_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M<T, U, V>() where T : class where U : class { }
            }
            """
        );

    [Test]
    public Task Fix_multiline_attribute_preserves_inline_constraint_section_and_documentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /// <summary>
                    /// Does nothing.
                    /// </summary>
                    [System.Obsolete(
                        "Old API")]
                    void M<T, U>() where T : class where U : class { }
                }↑
                """,
                """
                class C
                {
                    /// <summary>
                    /// Does nothing.
                    /// </summary>
                    [
                        System.Obsolete(
                        "Old API")
                    ]
                    void M<T, U>() where T : class where U : class { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_expanded_three_clause_constraint_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M<T, U, V>()
                    where T : class
                    where U : class
                    where V : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_expanded_constraint_section_after_continued_name() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void
                    M<T, U>()
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_expands_constraint_section_when_first_clause_shares_leading_comment_final_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U>()
                    /* first clause
             unchanged */ where T : class where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U>()
                    /* first clause
             unchanged */
                    where T : class
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_expands_constraint_section_after_normalizing_multiline_header_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public /* access
             unchanged */ static void M<T, U>() where T : class where U : class { }
            }↑
            """,
            """
            class C
            {
                public /* access
             unchanged */
                    static void M<T, U>()
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_constraint_spacing_when_expanding_authored_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U>()
                    where T:class,new() where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U>()
                    where T:class,new()
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_composes_multiline_constraint_type_arguments_when_expanding_authored_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U>()
                    where T : System.Collections.Generic.IEnumerable<

             U> where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U>()
                    where T
                        : System.Collections.Generic.IEnumerable<
                            U
                        >
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_clause_comments_when_expanding_mixed_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U>() where T : class // first clause

            /* second clause
             unchanged */

                    where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U>()
                    where T : class // first clause
                    /* second clause
                     unchanged */
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_directive_between_clauses_when_expanding_mixed_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U>() where T : class

            #pragma warning disable CS0618

                    where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U>()
                    where T : class
            #pragma warning disable CS0618
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_expands_mixed_constraint_section_with_directive_and_shared_comment_final_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<T, U>() where T : class

            #pragma warning disable CS0618

                    /* second clause
             unchanged */ where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M<T, U>()
                    where T : class
            #pragma warning disable CS0618
                    /* second clause
             unchanged */
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_all_header_boundaries_have_multiple_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public


            static


            void


            M


            <T, U>


            (T first, U second)


            where T : class


            where U : class
                { }
            }↑
            """,
            """
            class C
            {
                public
                    static
                    void
                    M
                    <T, U>
                    (T first, U second)
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_header_boundaries_have_whitespace_only_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public
             	
                    static
             	
                    void
             	
                    M
             	
                    <T, U>
             	
                    (T a, U b)
             	
                        where T : class
             	
                        where U : class
                { }
            }↑
            """,
            """
            class C
            {
                public
                    static
                    void
                    M
                    <T, U>
                    (T a, U b)
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_explicit_interface_boundaries_have_structural_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void

            System.IDisposable.


            Dispose

            ()
                { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void
                    System.IDisposable.
                    Dispose
                    ()
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_comments_at_header_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public /* access */ static /* lifetime */ void /* result */ M /* name */ <T> /* list */ ()
                    where T : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_line_comments_and_standalone_comments_surround_header_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public // access

            static // lifetime

            // result

            void
            // name
            M<T>()
            // constraint

            where T : class
                { }
            }↑
            """,
            """
            class C
            {
                public // access
                    static // lifetime
                    // result
                    void
                    // name
                    M<T>()
                        // constraint
                        where T : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_trailing_multiline_comments_separate_header_components() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public /* access
             unchanged */ static /* lifetime
            unchanged */ void /* result
              unchanged */ M() { }
            }↑
            """,
            """
            class C
            {
                public /* access
             unchanged */
                    static /* lifetime
            unchanged */
                    void /* result
              unchanged */
                    M()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_comments_precede_detached_lists_and_sibling_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M

            /* types */
            <T, U>
            // parameters

            (T first, U second)
            where T : class // first

            /* second
               unchanged */
            where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void M
                    /* types */
                    <T, U>
                    // parameters
                    (T first, U second)
                    where T : class // first
                    /* second
                       unchanged */
                    where U : class
                { }
            }
            """
        );

    // ToDo: dot as delimiter rules
    [Test]
    public Task Fix_preserves_explicit_interface_interior_and_boundary_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void
            System .
              IDisposable . /* interface */
            // name
            Dispose()
                { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void
                    System .
              IDisposable . /* interface */
                    // name
                    Dispose()
                { }
            }
            """
        );

    [Test]
    public Task Fix_composes_generic_return_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public
            System.Collections.Generic.List<

              int
            > M() => null;
            }↑
            """,
            """
            class C
            {
                public
                    System.Collections.Generic.List<
                        int
                    > M() =>
                    null;
            }
            """
        );

    // ToDo: multiline tuple rule
    [Test]
    public Task Fix_preserves_tuple_return_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public
            (int First,
             int Second) M() => (1, 2);
            }↑
            """,
            """
            class C
            {
                public
                    (int First,
             int Second) M() =>
                    (1, 2);
            }
            """
        );

    [Test]
    public Task Fix_composed_ref_return_type_preserves_inline_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int value;
                public
            ref  int M() => ref value;
            }↑
            """,
            """
            class C
            {
                int value;
                public
                    ref  int M() =>
                    ref value;
            }
            """
        );

    [Test]
    public Task Fix_composed_ref_readonly_return_type_normalizes_internal_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int value;
                public
            ref
             readonly  int M() => ref value;
            }↑
            """,
            """
            class C
            {
                int value;
                public
                    ref
                    readonly  int M() =>
                    ref value;
            }
            """
        );

    [Test]
    public Task Fix_composed_ref_type_normalizes_breaks_gaps_and_indentation_preserving_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public

                ref // retained

                 readonly /* interior
                  unchanged */

                   int M() { throw new System.Exception(); }
                }↑
                """,
                """
                class C
                {
                    public
                        ref // retained
                        readonly /* interior
                  unchanged */
                        int M()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_block_and_malformed_ref_type_formatting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                        ref // retained

                 readonly /* interior
                  unchanged */

                   int M()
                    { throw new System.Exception(); }
                }↑
                """,
                """
                class C
                {
                    public
                        ref // retained
                        readonly /* interior
                  unchanged */
                        int M()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_block_preserves_authored_ref_readonly_underlying_type_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                        ref readonly
                        int GetValue()
                    { throw new System.Exception(); }
                }↑
                """,
                """
                class C
                {
                    public
                        ref readonly
                        int GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_multiline_list_boundaries_preserves_parameter_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(

                int first, /* first */
                  int second
                            ) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        int first, /* first */
                        int second
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_observes_multiline_type_parameters_without_rewriting_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M<
            T,

              U
                        >() { }
            }↑
            """,
            """
            class C
            {
                void M<
                    T,
                    U
                >()
                { }
            }
            """
        );

    [Test]
    public Task Fix_normalizes_clause_boundaries_and_preserves_constraint_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void
                    M<T, U>()
            where T:
              class,

            new()
            where U : System.Collections.Generic.IEnumerable< T >
                { }
            }↑
            """,
            """
            class C
            {
                void
                    M<T, U>()
                        where T
                            : class,
                            new()
                        where U : System.Collections.Generic.IEnumerable< T >
                { }
            }
            """
        );

    [Test]
    public Task Fix_composed_list_expansion_preserves_multiline_parameter_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(int value /* explanation

                 unchanged */) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        int value /* explanation

                 unchanged */
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_composed_list_expansion_preserves_multiline_default_literal() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(string value = @"first

                 last") { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        string value = @"first

                 last"
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_parameter_boundaries_preserves_attributes_modifiers_and_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(
                [System.Runtime.InteropServices.In] ref int first,

                  out int second,
                params int [] remaining
                            )
                    { second = 0; }
                }↑
                """,
                """
                class C
                {
                    void M(
                        [System.Runtime.InteropServices.In] ref int first,
                        out int second,
                        params int [] remaining
                    )
                    {
                        second = 0;
                    }
                }
                """
            );
    [Test]
    public Task Fix_attribute_boundaries_preserves_documentation_and_exterior_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {


                    /* exterior
                       comment */
                    /// <summary>
                    /// Does nothing.
                    /// </summary>
                    [System.Obsolete(/* attribute
                       comment */ "Old API")]
                    [System.CLSCompliant(false)]

                    public void M() { }


                    /* exterior
                       comment */
                }↑
                """,
                """
                class C
                {


                    /* exterior
                       comment */
                    /// <summary>
                    /// Does nothing.
                    /// </summary>
                    [
                        System.Obsolete(/* attribute
                       comment */ "Old API")
                    ]
                    [System.CLSCompliant(false)]

                    public void M() { }


                    /* exterior
                       comment */
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_attribute_on_header_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] void M() { }
            }
            """
        );

    [Test]
    public Task Fix_multiline_attributes_before_inline_header_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete(/* attribute
                       comment */ "Old API")] public void M() { }

                    [return: System.Runtime.InteropServices.MarshalAs(
                        System.Runtime.InteropServices.UnmanagedType.I4)] int N() => 0;
                }↑
                """,
                """
                class C
                {
                    [
                        System.Obsolete(/* attribute
                       comment */ "Old API")
                    ]
                    public void M() { }

                    [return:
                        System.Runtime.InteropServices.MarshalAs(
                        System.Runtime.InteropServices.UnmanagedType.I4)
                    ]
                    int N() => 0;
                }
                """
            );

    [Test]
    public Task Fix_places_header_below_leading_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                /* exterior
                   comment */ public void O() { }

                /* exterior
                   comment */ string P() => string.Empty;
            }↑
            """,
            """
            class C
            {
                /* exterior
                   comment */
                public void O() { }

                /* exterior
                   comment */
                string P() => string.Empty;
            }
            """
        );

    [Test]
    [Arguments("\n")]
    [Arguments("\r\n")]
    [Arguments("\r")]
    [Arguments("\u0085")]
    [Arguments("\u2028")]
    [Arguments("\u2029")]
    public Task No_diagnostic_for_documentation_with_line_endings(string lineEnding) =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /// <summary>Does nothing.</summary>
                void M() { }
            }
            """.ReplaceLineEndings(lineEnding)
        );

    [Test]
    public Task Fix_reformats_method_leading_trivia_without_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
             public void M() { }

                    string N() => string.Empty;
            }↑
            """,
            """
            class C
            {
                public void M() { }

                string N() => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_composed_list_expansion_after_attributes_preserves_multiline_default_literal() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete]
                    public string M(string value = @"first

                 last") =>value;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public string M(
                        string value = @"first

                 last"
                    ) =>
                        value;
                }
                """
            );

    [Test]
    public Task Fix_return_attribute_before_expression_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [return: System.Runtime.InteropServices.MarshalAs(
                        System.Runtime.InteropServices.UnmanagedType.I4)]
                    int M() => 0;
                }↑
                """,
                """
                class C
                {
                    [return:
                        System.Runtime.InteropServices.MarshalAs(
                        System.Runtime.InteropServices.UnmanagedType.I4)
                    ]
                    int M() => 0;
                }
                """
            );

    [Test]
    public Task Fix_preserves_active_and_disabled_header_branches_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols("PUBLIC")
            .VerifyAsync(
                """
                ↓class C
                {
                    static
                #if PUBLIC

                public

                #else
                 private     /* disabled */

                #endif

                void M()
                    { }
                }↑
                """,
                """
                class C
                {
                    static
                #if PUBLIC
                        public
                #else
                 private     /* disabled */

                #endif
                        void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_preserves_active_and_disabled_header_branches_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    static
                #if PUBLIC

                public

                #else
                 private     /* disabled */

                #endif

                void M()
                    { }
                }↑
                """,
                """
                class C
                {
                    static
                #if PUBLIC

                public

                #else
                        private     /* disabled */
                #endif
                        void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_preserves_header_directive_text_and_order() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public

            #pragma warning disable CS0618

            static
            #nullable enable

            void M<T>()
            #region Constraints

            where T : class
            #endregion

                { }
            }↑
            """,
            """
            class C
            {
                public
            #pragma warning disable CS0618
                    static
            #nullable enable
                    void M<T>()
            #region Constraints
                        where T : class
            #endregion
                { }
            }
            """
        );

    [Test]
    public Task Fix_headers_of_semicolon_only_methods() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract partial class C
                {
                    public   abstract

                void M ( ) ;

                    partial   void N <T> (T value) ;

                    [System.Runtime.InteropServices.DllImport("native")]
                    public   static   extern void P ( ) ;
                }

                interface I
                {
                    void   M <T> ( )

                where T:class ;
                }↑
                """,
                """
                abstract partial class C
                {
                    public   abstract
                        void M ( ) ;

                    partial   void N <T> (T value) ;

                    [System.Runtime.InteropServices.DllImport("native")]
                    public   static   extern void P ( ) ;
                }

                interface I
                {
                    void   M <T> ( )
                        where T:class ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_sibling_method_like_kinds() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public   C ( ) { }
                ~C ( ) { }
                public static C operator + (C first, C second) =>first;
                public static implicit operator int (C value) =>0;
                int P =>0;
                int this[int value] =>value;
                int Q { get =>0; }
            }
            """
        );

    [Test]
    public Task Fix_local_function_start_preserves_unsupported_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()
                    { return Local(); int   Local ( ) =>0; }
                }↑
                """,
                """
                class C
                {
                    int M()
                    {
                        return Local();
                        int   Local ( ) =>0;
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_top_level_local_function() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine(M());
                static   int M ( ) =>0;
                """
            );

    [Test]
    public Task Fix_when_body_movement_alone_satisfies_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                    public void M() { }
                }↑
                """,
                """
                class C
                {
                    public void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_name_movement_satisfies_width_without_return_type_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void M() { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_expands_whole_constraint_section_even_when_moving_only_last_clause_would_satisfy_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T, U>() where T : class where U : class { }
                }↑
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_moving_both_constraints_satisfies_width_before_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T, U>() where T : class where U : class { }
                }↑
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_name_movement_is_required_after_constraint_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void Method<T>() where T : class { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        Method<T>()
                            where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_return_type_movement_is_also_required() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void M() { }
                }↑
                """,
                """
                class C
                {
                    public static
                        void
                        M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_chops_parameters_then_moves_name_without_moving_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void Method(int first, int second) { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        Method(
                            int first,
                            int second
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_composed_width_chops_parameters_before_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void Method(int a, /* p */ int b) { }
                }↑
                """,
                """
                class C
                {
                    public static void Method(
                        int a, /* p */
                        int b
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_composed_width_normalizes_multiline_empty_parameter_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void Method(

                 /* empty */
                  ) { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        Method(
                        /* empty */
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_composed_width_normalizes_parameter_commas_comments_and_directives() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void Method( // opening
                 int first // first
                ,

                #pragma warning disable CS0618
                  /* second
                 unchanged */ int second
                 ) { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        Method( // opening
                            int first // first
                            ,
                #pragma warning disable CS0618
                            /* second
                           unchanged */
                            int second
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_composed_width_preserves_detached_openers_and_reindents_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void MethodName
                        <T, U>
                        (T first,
                 U second
                )
                        where T : class
                        where U : class
                    { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        MethodName
                        <T, U>
                        (
                            T first,
                            U second
                        )
                            where T : class
                            where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_method_owned_width_stops_before_ref_readonly_return_type_at_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                ↓class C
                {
                    static int value;
                    public static ref readonly int M() => ref value;
                }↑
                """,
                """
                class C
                {
                    static int value;
                    public static ref readonly int
                        M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task Fix_method_owned_width_moves_whole_ref_readonly_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    static int value;
                    public static ref readonly int M() => ref value;
                }↑
                """,
                """
                class C
                {
                    static int value;
                    public static
                        ref readonly int
                        M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task Fix_method_owned_width_moves_whole_ref_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                ↓class C
                {
                    static int value;
                    public static ref int M() => ref value;
                }↑
                """,
                """
                class C
                {
                    static int value;
                    public static
                        ref int
                        M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task Fix_method_owned_width_preserves_authored_ref_type_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    static int value;
                    public static ref readonly
                      int GetCurrentValue()
                    { return ref value; }
                }↑
                """,
                """
                class C
                {
                    static int value;
                    public static
                        ref readonly
                        int
                        GetCurrentValue()
                    {
                        return ref value;
                    }
                }
                """
            );

    [Test]
    public Task Fix_method_owned_width_preserves_first_header_ref_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                    int value;
                    ref readonly System . Int32 M() => ref value;
                }↑
                """,
                """
                class C
                {
                    int value;
                    ref readonly System . Int32
                        M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_overlong_ref_type_interior_after_method_owned_fallbacks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    public
                        ref readonly System . Int32
                        M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task Fix_chops_parameters_before_required_name_and_return_type_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void MethodWithAVeryLongName(int first, int second) { }
                }↑
                """,
                """
                class C
                {
                    public static
                        void
                        MethodWithAVeryLongName(
                            int first,
                            int second
                        )
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_after_width_fallback_is_exhausted() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    public static
                        void
                        MethodWithAVeryLongName(
                            int first,
                            int second
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_does_not_insert_blank_first_line_when_return_type_is_first_component() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                    void MethodWithAVeryLongName() { }
                }↑
                """,
                """
                class C
                {
                    void
                        MethodWithAVeryLongName()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_preserves_authored_detached_lists_during_width_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void MethodWithAVeryLongName
                        <T>
                        (T value)
                    { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        MethodWithAVeryLongName
                        <T>
                        (T value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_reindents_constraints_after_width_wraps_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void Method<T>()
                        where T : class
                    { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        Method<T>()
                            where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_width_moves_explicit_interface_specifier_and_method_name_together() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C : System.IDisposable
                {
                    void System.IDisposable.Dispose() { }
                }↑
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable.Dispose()
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_declaration_is_one_character_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class C
                {
                    void M() { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_declaration_is_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    void M() { }
                }
                """
            );

    [Test]
    public Task Fix_when_declaration_is_one_character_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M() { }
                }↑
                """,
                """
                class C
                {
                    void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_counts_preserved_inline_spacing_when_deciding_whether_to_wrap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓class C
                {
                    void    M() { }
                }↑
                """,
                """
                class C
                {
                    void    M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_rechecks_width_after_normalizing_continuation_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                 void MMMMMM()
                    { }
                }↑
                """,
                """
                class C
                {
                    public
                        void
                        MMMMMM()
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_tab_expanded_width_is_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                	void M() { }
                }
                """
            );

    [Test]
    public Task Fix_when_tab_expanded_width_is_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                ↓class C
                {
                	void M() { }
                }↑
                """,
                """
                class C
                {
                	void M()
                	{ }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_tab_uses_custom_indent_size_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                class C
                {
                	void M() { }
                }
                """
            );

    [Test]
    public Task Fix_when_tab_uses_custom_indent_size_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .WithMaxLineLength(13)
            .VerifyAsync(
                """
                ↓class C
                {
                	void M() { }
                }↑
                """,
                """
                class C
                {
                	void M()
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_counts_tab_in_trailing_comment_as_indent_size_with_space_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M() { } //	X
                }↑
                """,
                """
                class C
                {
                    void M()
                    { } //	X
                }
                """
            );

    [Test]
    public Task Fix_when_trailing_comment_makes_full_line_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M() { } // explanation
                }↑
                """,
                """
                class C
                {
                    void M()
                    { } // explanation
                }
                """
            );

    [Test]
    public Task Fix_counts_utf16_units_in_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M() { } // 😀
                }↑
                """,
                """
                class C
                {
                    void M()
                    { } // 😀
                }
                """
            );

    [Test]
    public Task Fix_uses_two_space_header_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  public
                        void
                        M<T>()
                            where T : class
                  { }
                }↑
                """,
                """
                class C
                {
                  public
                    void
                    M<T>()
                      where T : class
                  { }
                }
                """
            );

    [Test]
    public Task Fix_uses_three_space_header_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C
                {
                   public
                void M<T>()
                where T : class
                   { }
                }↑
                """,
                """
                class C
                {
                   public
                      void M<T>()
                         where T : class
                   { }
                }
                """
            );

    [Test]
    public Task Fix_replaces_equal_length_wrong_style_header_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                	public
                  void M<T>()
                   where T : class
                	{ }
                }↑
                """,
                """
                class C
                {
                	public
                		void M<T>()
                			where T : class
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_normalizes_existing_owned_header_endings_to_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    public\r\n        void M()\n    { }\n}↑",
                """
                class C
                {
                    public
                        void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_normalizes_existing_owned_header_endings_to_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    public\n        void M()\r\n    { }\r\n}↑",
                "class C\r\n{\r\n    public\r\n        void M()\r\n    { }\r\n}"
            );

    [Test]
    public Task Fix_normalizes_existing_owned_header_endings_to_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\r{\r    public\n        void M()\r    { }\r}↑",
                "class C\r{\r    public\r        void M()\r    { }\r}"
            );

    [Test]
    public Task Fix_composed_header_and_parameter_boundaries_normalizes_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    public\r\n        void M(\r\n int value)\n    { }\n}↑",
                """
                class C
                {
                    public
                        void M(
                            int value
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_preserves_existing_header_ending_while_inferring_relocated_body_ending() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r\n{\n    public\rvoid\tM() { return; }\n}↑",
                "class C\r\n{\n    public\r        void\tM()\r\n    {\r\n        return;\r\n    }\n}"
            );

    [Test]
    public Task Fix_when_all_header_continuations_are_over_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public
                        static
                            void
                                M
                                    <T, U>
                                        (T first, U second)
                                            where T : class
                                                where U : class
                { }
            }↑
            """,
            """
            class C
            {
                public
                    static
                    void
                    M
                    <T, U>
                    (T first, U second)
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_authored_break_before_explicit_interface_specifier_and_name() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C : System.IDisposable
            {
                void
                    System.IDisposable.Dispose
                    ()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_explicit_interface_boundaries_have_whitespace_only_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void
             	
                        System.IDisposable.
             	
            Dispose
             	
            ()
                { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void
                    System.IDisposable.
                    Dispose
                    ()
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_directive_between_explicit_interface_specifier_and_method_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void System.IDisposable.

            #pragma warning disable CS0618

            Dispose()
                { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void System.IDisposable.
            #pragma warning disable CS0618
                    Dispose()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_nongeneric_parameter_list_has_structural_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M

             	

            ()
                { }
            }↑
            """,
            """
            class C
            {
                void M
                    ()
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_line_comments_at_every_header_boundary() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public // access
                    static // lifetime
                    void // result
                    M // name
                    <T, U> // types
                    (T first, U second) // parameters
                        where T : class // first constraint
                        where U : class // second constraint
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_multiline_comments_separate_lists_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void M /* name
             unchanged */ <T, U> /* types
             unchanged */ (T first, U second) /* parameters
             unchanged */ where T : class /* constraint
             unchanged */ where U : class { }
            }↑
            """,
            """
            class C
            {
                void M /* name
             unchanged */
                    <T, U> /* types
             unchanged */
                    (T first, U second) /* parameters
             unchanged */
                    where T : class /* constraint
             unchanged */
                    where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_directives_at_list_name_and_constraint_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                void
            #pragma warning disable CS0618

            M
            #pragma warning disable CS0618

            <T, U>
            #pragma warning disable CS0618

            (T first, U second)
            #pragma warning disable CS0618

            where T : class
            #pragma warning disable CS0618

            where U : class
                { }
            }↑
            """,
            """
            class C
            {
                void
            #pragma warning disable CS0618
                    M
            #pragma warning disable CS0618
                    <T, U>
            #pragma warning disable CS0618
                    (T first, U second)
            #pragma warning disable CS0618
                        where T : class
            #pragma warning disable CS0618
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_composes_generic_explicit_interface_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓interface I<T>
            {
                void M<U>(U value);
            }
            class C : I<int>
            {
                void
            I <
             int
            > . M<U>(U value) { }
            }↑
            """,
            """
            interface I<T>
            {
                void M<U>(U value);
            }
            class C : I<int>
            {
                void
                    I <
                        int
                    > . M<U>(U value)
                { }
            }
            """
        );

    // ToDo: fuck, that was an option?. Attribute for generic parameter rule
    [Test]
    public Task Fix_preserves_type_parameter_attributes_and_removes_list_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓[System.AttributeUsage(System.AttributeTargets.GenericParameter)]
            class AAttribute : System.Attribute { }
            class C
            {
                void M  <
            [A] T,

              U
            >() { }
            }↑
            """,
            """
            [System.AttributeUsage(System.AttributeTargets.GenericParameter)]
            class AAttribute : System.Attribute { }
            class C
            {
                void M  <
                    [A] T,
                    U
                >()
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_inside_parameter_list_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(
                #if FIRST

                 int value

                #else
                          string  value
                #endif
                ) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                #if FIRST
                        int value
                #else
                          string  value
                #endif
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_inside_parameter_list_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M(
                #if FIRST

                 int value

                #else
                          string  value
                #endif
                ) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                #if FIRST

                 int value

                #else
                        string  value
                #endif
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_counts_attribute_prefix_in_full_line_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] void M() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M() { }
                }
                """
            );

    [Test]
    public Task Fix_replaces_tabs_with_equal_length_spaces_when_space_style_is_configured() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("space")
            .WithIndentSize(1)
            .VerifyAsync(
                """
                ↓class C
                {
                 public
                		void M()
                 { }
                }↑
                """,
                """
                class C
                {
                 public
                  void M()
                 { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_case_insensitive_tab_style() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("TaB")
            .WithIndentSize(8)
            .VerifyAsync(
                """
                class C
                {
                	public
                		void M()
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_uses_default_indentation_for_invalid_style() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("invalid")
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                		void M()
                    { }
                }↑
                """,
                """
                class C
                {
                    public
                        void M()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_preserves_single_line_comment_barrier_between_interface_specifier_and_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void System.IDisposable.   // interface

            Dispose() { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void System.IDisposable.   // interface
                    Dispose()
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_block_comment_barrier_between_interface_specifier_and_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C : System.IDisposable
            {
                void System.IDisposable. /* interface */

            Dispose() { }
            }↑
            """,
            """
            class C : System.IDisposable
            {
                void System.IDisposable. /* interface */
                    Dispose()
                { }
            }
            """
        );

    [Test]
    public Task Fix_composed_ref_type_infers_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public

                ref
                 readonly int M() { throw new System.Exception(); }
                }↑
                """,
                """
                class C
                {
                    public
                        ref
                        readonly int M()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_ref_type_infers_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r\n{\r\n    public\r\n\r\nref\r\n readonly int M() { throw new System.Exception(); }\r\n}↑",
                "class C\r\n{\r\n    public\r\n        ref\r\n        readonly int M()\r\n    {\r\n        throw new System.Exception();\r\n    }\r\n}"
            );

    [Test]
    public Task Fix_composed_ref_type_infers_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r{\r    public\r\rref\r readonly int M() { throw new System.Exception(); }\r}↑",
                "class C\r{\r    public\r        ref\r        readonly int M()\r    {\r        throw new System.Exception();\r    }\r}"
            );

    [Test]
    public Task Fix_composed_ref_type_normalizes_owned_line_endings_preserving_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    public\r\n\r\nref // retained\r\n\r\n readonly /* interior\runchanged */\r int M() { throw new System.Exception(); }\n}↑",
                "class C\n{\n    public\n        ref // retained\n        readonly /* interior\runchanged */\n        int M()\n    {\n        throw new System.Exception();\n    }\n}"
            );
}

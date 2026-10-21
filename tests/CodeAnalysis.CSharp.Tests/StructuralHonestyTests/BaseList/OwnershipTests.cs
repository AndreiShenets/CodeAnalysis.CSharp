using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

public class OwnershipTests
{
    [Test]
    public Task No_diagnostic_for_nested_type_arguments_not_counted_as_base_entries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IGeneric<T, U, V> { }
            interface ISecond { }
            class C : IGeneric<int, string, object>, ISecond { }
            struct S : IGeneric<int, string, object> { }
            """
        );

    [Test]
    public Task Fix_multiline_generic_type_composes_base_and_type_argument_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IGeneric<T> { }
                interface ISecond { }
                class C
                    : IGeneric<

                  int /* interior
                 unchanged */
                  >, ISecond
                { }↑
                """,
                """
                interface IGeneric<T> { }
                interface ISecond { }
                class C
                    : IGeneric<
                        int /* interior
                 unchanged */
                    >,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_moving_generic_entry_composes_nested_type_argument_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface IGeneric<T> { }
                interface IThird { }
                struct S : IFirst, IGeneric<
                 System.Collections.Generic.Dictionary<
                   int,
                string
                   >
                >, IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface IGeneric<T> { }
                interface IThird { }
                struct S : IFirst,
                    IGeneric<
                        System.Collections.Generic.Dictionary<
                            int,
                            string
                        >
                    >,
                    IThird
                { }
                """
            );

    [Test]
    public Task Fix_simple_qualified_type_interior_retains_authored_breaks_and_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓namespace N
                {
                    interface IFirst { }
                }
                interface ISecond { }
                class C : N /* type interior */
                  .
                 IFirst, ISecond
                { }↑
                """,
                """
                namespace N
                {
                    interface IFirst { }
                }
                interface ISecond { }
                class C : N /* type interior */
                  .
                 IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_single_base_entry_composes_multiline_type_preserving_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IGeneric<T> { }
                class C
                    : IGeneric<

                  int /* interior
                 unchanged */
                  >
                { }↑
                """,
                """
                interface IGeneric<T> { }
                class C
                    : IGeneric<
                        int /* interior
                 unchanged */
                    >
                { }
                """
            );

    [Test]
    public Task Fix_base_boundaries_preserves_documentation_attributes_body_and_sibling_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                /// <summary>
                ///   Exact documentation.
                /// </summary>
                [System.Obsolete("legacy")]
                class C :
                IFirst, ISecond /* exterior
                 unchanged */

                  { }


                struct Following { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                /// <summary>
                ///   Exact documentation.
                /// </summary>
                [System.Obsolete("legacy")]
                class C :
                    IFirst,
                    ISecond /* exterior
                 unchanged */

                  { }


                struct Following { }
                """
            );

    [Test]
    public Task No_diagnostic_for_final_entry_exterior_multiline_comment_and_body_gap() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            class C
                : IFirst, ISecond /* exterior
             unchanged */

              { }
            """
        );

    [Test]
    public Task Fix_internal_boundaries_preserves_trivia_before_parent_owned_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                struct S

                // parent-owned

                  : // colon-owned

                IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                struct S

                // parent-owned

                  : // colon-owned
                    IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_base_entries_does_not_rewrite_following_canonical_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C<T> :
                IFirst, ISecond
                    where T : class

                  { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C<T> :
                    IFirst,
                    ISecond
                    where T : class

                  { }
                """
            );

    [Test]
    public Task Fix_record_entries_preserves_final_terminator_and_exterior_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                record R :
                IFirst, ISecond /* exterior
                 unchanged */

                  ; // final

                struct Following { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                record R :
                    IFirst,
                    ISecond /* exterior
                 unchanged */

                  ; // final

                struct Following { }
                """
            );

    [Test]
    public Task Fix_base_and_type_argument_eols_preserve_final_exterior_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface IG<T> { }\r\ninterface ISecond { }\r\nclass C\r\n    : IG<\r\n int\r >,\r\nISecond\r\n\r\n  { }↑",
                "interface IG<T> { }\ninterface ISecond { }\nclass C\r\n    : IG<\n        int\n    >,\n    ISecond\r\n\r\n  { }"
            );

    [Test]
    public Task No_diagnostic_for_final_exterior_directive_and_disabled_text() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "interface IFirst { }\nclass C\n    : IFirst\r\n\r\n \t#if FIRST  \r\n\r\n  #else \r disabled\r\n\n #endif \r\n\r\n  { }"
            );

    [Test]
    public Task Fix_exhausted_base_width_expands_nested_type_argument_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓interface IG<T> { }
                class C
                    : IG<System.Collections.Generic.Dictionary<int, string>>
                { }↑
                """,
                """
                interface IG<T> { }
                class C
                    : IG<
                        System.Collections.Generic.Dictionary<
                            int,
                            string
                        >
                    >
                { }
                """
            );
}

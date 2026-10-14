using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ArgumentList;

public class Tests
{
    [Test]
    public Task Fix_argument_directive_eols_and_comma_closer_gaps_with_second_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "class C : System.Exception\r\n{\r\n    ↓ASCA0001↓C()\r\n        : base↓(\r\n\r\n  #if FIRST  \r\n\r\n \"first\"\r\n\r\n  #else  \r\r\n    \"second\" /* untouched */\r\n\r\n  #endif\n\r\n  #pragma warning disable CS0618  \r\n\r\n ,\r\n\r\n null\r\n\r\n  #pragma warning restore CS0618  \r\r\n )↑\r\n    { }↑\r\n}",
                "class C : System.Exception\r\n{\r\n    C()\n        : base(\n  #if FIRST  \r\n\r\n \"first\"\r\n\r\n  #else  \r            \"second\" /* untouched */\n  #endif\n  #pragma warning disable CS0618  \r\n            ,\n            null\n  #pragma warning restore CS0618  \r        )\n    { }\r\n}"
            );

    [Test]
    public Task Fix_argument_directive_eols_and_comma_closer_gaps_with_first_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "class C : System.Exception\r\n{\r\n    ↓ASCA0001↓C()\r\n        : base↓(\r\n\r\n  #if FIRST  \r\n\r\n \"first\"\r\n\r\n  #else  \r\r\n    \"second\" /* untouched */\r\n\r\n  #endif\n\r\n  #pragma warning disable CS0618  \r\n\r\n ,\r\n\r\n null\r\n\r\n  #pragma warning restore CS0618  \r\r\n )↑\r\n    { }↑\r\n}",
                "class C : System.Exception\r\n{\r\n    C()\n        : base(\n  #if FIRST  \r\n            \"first\"\n  #else  \r\r\n    \"second\" /* untouched */\r\n\r\n  #endif\n  #pragma warning disable CS0618  \r\n            ,\n            null\n  #pragma warning restore CS0618  \r        )\n    { }\r\n}"
            );

    [Test]
    public Task Fix_conditional_argument_second_branch_preserves_disabled_first_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base↓(

                #if FIRST

                  "first"

                #else

                   "second" /* disabled spacing */

                #endif

                 )↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                #if FIRST

                  "first"

                #else
                            "second" /* disabled spacing */
                #endif
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_conditional_argument_first_branch_preserves_disabled_second_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base↓(

                #if FIRST

                  "first"

                #else

                   "second" /* disabled spacing */

                #endif

                 )↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                #if FIRST
                            "first"
                #else

                   "second" /* disabled spacing */

                #endif
                        )
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_neighboring_member_exceeds_width_but_initializer_arguments_fit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C() : base("x") { } int extraordinarilyLongField;
                }
                """
            );

    [Test]
    public Task Fix_raw_literal_argument_start_preserves_literal_indentation_and_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """"
                class C : System.Exception
                {
                    ↓ASCA0001↓C() : base↓("""
                  first

                  last
                  """)↑ { }↑
                }
                """",
                """"
                class C : System.Exception
                {
                    C()
                        : base(
                            """
                  first

                  last
                  """
                        )
                    { }
                }
                """"
            );

    [Test]
    public Task Fix_tab_inside_literal_uses_configured_width_without_changing_token() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                  C()
                    : base↓("a	b")↑
                  { }
                }
                """,
                """
                class C : System.Exception
                {
                  C()
                    : base(
                      "a	b"
                    )
                  { }
                }
                """
            );

    [Test]
    public Task Fix_protected_detached_argument_opener_keeps_initializer_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓ASCA0001↓public
                C(string value)
                        ↓ASCA0001↓: base // arguments
                ↓(
                value
                )↑↑ { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    public
                        C(string value)
                        : base // arguments
                        (
                            value
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_argument_width_then_parameter_width_stops_before_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓ASCA0001↓public C↓(string message, System.Exception exception)↑ : base↓(message, exception)↑ { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    public C(
                        string message,
                        System.Exception exception
                    )
                        : base(
                            message,
                            exception
                        )
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_unavoidable_argument_interior_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    public C(int x)
                        : base(
                            "An indivisible string that remains overlong"
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_argument_comments_standalone_comma_and_closer_use_list_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C(string message, System.Exception inner)
                        : base↓(/* opener */ message

                /* comma */ , // separator

                // next
                inner

                // close
                )↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C(string message, System.Exception inner)
                        : base(/* opener */
                            message
                            /* comma */
                            , // separator
                            // next
                            inner
                        // close
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_multiline_empty_list_removes_gaps_without_collapsing_shape() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓C() : base↓(

                // reserved

                 )↑ { }↑
                }
                """,
                """
                class C
                {
                    C()
                        : base(
                        // reserved
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_named_ref_in_and_out_arguments_preserve_argument_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B
                {
                    protected B(ref int first, in int second, out int third) => third = 0;
                }
                class C : B
                {
                    ↓ASCA0001↓C(ref int value) : base↓(
                first: ref   value, second: in value, third: out int ignored)↑ { }↑
                }
                """,
                """
                class B
                {
                    protected B(ref int first, in int second, out int third) => third = 0;
                }
                class C : B
                {
                    C(ref int value)
                        : base(
                            first: ref   value,
                            second: in value,
                            third: out int ignored
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_multiline_verbatim_literal_is_opaque_after_argument_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓ASCA0001↓C() : base↓(@"first

                 exact last")↑ { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                            @"first

                 exact last"
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_primary_base_creation_and_invocation_hosts_route_to_their_supported_owner() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B
                {
                    protected B(int first, int second) { }
                }
                class C() : B↓(
                1, 2)↑
                {
                    object field = new BProxy↓(
                    1, 2)↑;
                    static object Make() =>
                        F↓(
                    1, 2)↑;
                    static object F(int first, int second) => null;
                }
                class BProxy(int first, int second) { }
                """,
                """
                class B
                {
                    protected B(int first, int second) { }
                }
                class C() : B(
                    1,
                    2
                )
                {
                    object field = new BProxy(
                        1,
                        2
                    );
                    static object Make() =>
                        F(
                            1,
                            2
                        );
                    static object F(int first, int second) => null;
                }
                class BProxy(int first, int second) { }
                """
            );

    [Test]
    public Task No_diagnostic_at_initializer_argument_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base("123456")
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_one_below_initializer_argument_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base("123456")
                    { }
                }
                """
            );

    [Test]
    public Task Fix_one_above_initializer_argument_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base↓("123456")↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                            "123456"
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_utf16_surrogate_pair_contributes_two_columns() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(19)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base↓("😀")↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                            "😀"
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_full_line_comment_suffix_chops_once_despite_unavoidable_overlength() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base↓("value")↑ // This comment exceeds the available line length.
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                            "value"
                        ) // This comment exceeds the available line length.
                    { }
                }
                """
            );

    [Test]
    public Task Fix_width_chops_initializer_arguments_before_short_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓ASCA0001↓C(string value) : base↓(value, new System.Exception())↑ { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    C(string value)
                        : base(
                            value,
                            new System.Exception()
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_initializer_argument_boundaries_after_parent_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓ASCA0001↓public C(string message, System.Exception inner) : base↓(
                message, inner)↑ { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    public C(string message, System.Exception inner)
                        : base(
                            message,
                            inner
                        )
                    { }
                }
                """
            );
}

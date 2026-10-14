using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.ExpressionBody;

public class Tests
{
    [Test]
    public Task Fix_leading_arrow_joins_separated_constructor_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    C()
                        ↓=>
                            System.GC.KeepAlive(this)↑;
                }
                """,
                """
                class C
                {
                    C()
                        => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_static_constructor_leading_arrow_joins_across_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    static C()
                        ↓=>


                            System.GC.KeepAlive(0)↑;
                }
                """,
                """
                class C
                {
                    static C()
                        => System.GC.KeepAlive(0);
                }
                """
            );

    [Test]
    public Task Fix_separated_initializer_moves_arrow_and_joins_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public C()
                        : base() ↓=>
                            System.GC.KeepAlive(this)↑;↑
                }
                """,
                """
                class C
                {
                    public C()
                        : base()
                        => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_initializer_width_reapplies_join_after_requiring_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public C(int value) : base() ↓ASCA0001↓=> System.GC.KeepAlive↓(value)↑↑;↑
                }
                """,
                """
                class C
                {
                    public C(int value)
                        : base()
                        => System.GC.KeepAlive(
                            value
                        );
                }
                """
            );

    [Test]
    public Task Fix_leading_arrow_join_composes_multiline_argument_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    C()
                        ↓ASCA0001↓=>
                            System.GC.KeepAlive↓(
                  this
                 )↑↑;
                }
                """,
                """
                class C
                {
                    C()
                        => System.GC.KeepAlive(
                            this
                        );
                }
                """
            );

    [Test]
    public Task Fix_required_leading_arrow_preserves_directive_barrier_with_first_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓C()
                        : base() ↓=>

                #if FIRST

                 System.GC.KeepAlive(this)↑
                #else
                  System.GC.KeepAlive( 0 )
                #endif
                    ;↑
                }
                """,
                """
                class C
                {
                    C()
                        : base()
                        =>
                #if FIRST
                            System.GC.KeepAlive(this)
                #else
                  System.GC.KeepAlive( 0 )
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_required_leading_arrow_preserves_directive_barrier_with_second_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓C()
                        : base() ↓=>

                #if FIRST

                 System.GC.KeepAlive(this)
                #else
                  System.GC.KeepAlive( 0 )↑
                #endif
                    ;↑
                }
                """,
                """
                class C
                {
                    C()
                        : base()
                        =>
                #if FIRST

                 System.GC.KeepAlive(this)
                #else
                            System.GC.KeepAlive( 0 )
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_leading_and_trailing_arrow_choices_without_initializer() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C() => System.GC.KeepAlive(this);
                C(int x) =>
                    System.GC.KeepAlive(x);
                C(string x)
                    => System.GC.KeepAlive(x);
                static C() => System.GC.KeepAlive(0);
            }
            """
        );

    [Test]
    public Task Fix_trailing_colon_initializer_requires_leading_attached_arrow_pair() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public C() ↓:
                base()↑ => System.GC.KeepAlive(this);↑
                }
                """,
                """
                class C
                {
                    public C() :
                        base()
                        => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_static_constructor_continued_header_and_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓static
                C() ↓=> System.GC.KeepAlive(0)↑

                        /* end */ ;↑
                }
                """,
                """
                class C
                {
                    static
                        C() =>
                        System.GC.KeepAlive(0)
                    /* end */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_partial_expression_implementation_with_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                partial class C
                {
                    public partial C();
                    ↓ASCA0001↓[System.Obsolete] public partial
                C() ↓=> System.GC.KeepAlive(this)↑;↑
                }
                """,
                """
                partial class C
                {
                    public partial C();
                    [System.Obsolete]
                    public partial
                        C() =>
                        System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_header_and_arrow_multiline_comments_preserve_attached_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓C() /* header
                 exact */ => System.GC.KeepAlive(this);↑
                    C(int x)
                        ↓=> /* arrow
                 exact */ /* adjacent */ System.GC.KeepAlive(x)↑;
                }
                """,
                """
                class C
                {
                    C() /* header
                 exact */
                        => System.GC.KeepAlive(this);
                    C(int x)
                        => /* arrow
                 exact */ /* adjacent */
                            System.GC.KeepAlive(x);
                }
                """
            );

    [Test]
    public Task Fix_leading_arrow_comment_and_expression_guard_use_separate_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                  ↓ASCA0001↓C()
                /* arrow */ ↓=>

                /* expression
                 detail */ System.GC.KeepAlive(this)↑;↑
                }
                """,
                """
                class C
                {
                  C()
                    /* arrow */
                    =>
                      /* expression
                       detail */
                      System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_expression_arguments_expand_after_body_separation_with_unavoidable_prefix_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    C(int value) =>
                        System.GC.KeepAlive↓(value)↑;
                }
                """,
                """
                class C
                {
                    C(int value) =>
                        System.GC.KeepAlive(
                            value
                        );
                }
                """
            );

    [Test]
    public Task Fix_expression_width_uses_trailing_arrow_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    public C(int value) ↓=> System.GC.KeepAlive(value)↑;
                }
                """,
                """
                class C
                {
                    public C(int value) =>
                        System.GC.KeepAlive(value);
                }
                """
            );

    [Test]
    public Task Fix_separated_initializer_requires_leading_arrow_and_nested_protected_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public C()
                        : base() ↓=> // body

                 System.GC.KeepAlive(this)↑
                         ;↑
                }
                """,
                """
                class C
                {
                    public C()
                        : base()
                        => // body
                            System.GC.KeepAlive(this)
                    ;
                }
                """
            );
}

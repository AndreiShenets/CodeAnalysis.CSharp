using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

public class CompositionTests
{
    [Test]
    public Task Fix_composed_authored_ref_return_type_start_and_expression_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    ↓ASCA0001↓public
                ref  int M() ↓=> ref value↑;↑
                }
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
    public Task Fix_composed_authored_ref_readonly_return_type_start_and_internal_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    ↓ASCA0001↓public
                ↓ref
                 readonly  int↑ M() ↓=> ref value↑;↑
                }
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
    public Task Fix_composed_return_type_start_and_child_gaps_preserves_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public

                ↓ref // retained

                 readonly /* interior
                  unchanged */

                   int↑ M() ↓{ throw new System.Exception(); }↑↑
                }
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
    public Task Fix_composed_child_gaps_with_already_correct_return_type_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public
                        ↓ref // retained

                 readonly /* interior
                  unchanged */

                   int↑ M()
                    ↓{ throw new System.Exception(); }↑
                }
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
    public Task No_diagnostic_for_composed_authored_ref_readonly_underlying_type_break() =>
        StructuralHonestyAnalyzer.VerifyAsync(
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
    public Task Fix_composed_width_moves_whole_ref_type_and_normalizes_child_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public static ↓ref // retained

                 int↑ GetValue() ↓{ throw new System.Exception(); }↑↑
                }
                """,
                """
                class C
                {
                    public static
                        ref // retained
                        int GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_width_moves_whole_ref_readonly_type_preserving_delegated_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public static ↓ref

                 readonly /* retained
                interior */
                  System . Int32↑ GetValue() ↓{ throw new System.Exception(); }↑↑
                }
                """,
                """
                class C
                {
                    public static
                        ref
                        readonly /* retained
                interior */
                        System . Int32
                        GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_attributes_constraints_and_expression_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    ↓ASCA0001↓[System.Obsolete] public ↓ref /* reference
                retained */ readonly

                int↑ M<T, U>() where T : class where U : class => ref value;↑
                }
                """,
                """
                class C
                {
                    int value;
                    [System.Obsolete]
                    public ref /* reference
                retained */
                        readonly
                        int M<T, U>()
                            where T : class
                            where U : class
                        => ref value;
                }
                """
            );

    [Test]
    public Task Fix_composed_declaration_leading_ref_attributes_and_block_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓[System.Obsolete] ↓ref
                readonly /* result
                 retained */ int↑ M() ↓{ throw new System.Exception(); }↑↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    ref
                        readonly /* result
                 retained */
                        int M()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_trailing_arrow_keeps_ref_expression_at_method_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    ↓ref
                int↑ M() ↓=> ref value↑;
                }
                """,
                """
                class C
                {
                    int value;
                    ref
                        int M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task Fix_composed_leading_arrow_joins_only_its_owned_whitespace_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    public
                        ↓ref
                readonly
                int↑ M()
                        ↓=>

                                ref value↑;
                }
                """,
                """
                class C
                {
                    int value;
                    public
                        ref
                        readonly
                        int M()
                        => ref value;
                }
                """
            );

    [Test]
    public Task Fix_composed_required_leading_arrow_preserves_expression_comment_barrier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    ↓ASCA0001↓public ↓ref
                int↑ M<T>() where T : class ↓=> // result
                ref value↑;↑
                }
                """,
                """
                class C
                {
                    int value;
                    public ref
                        int M<T>()
                            where T : class
                        => // result
                            ref value;
                }
                """
            );

    [Test]
    public Task Fix_composed_width_uses_increased_internal_indentation_before_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public ↓ref
                 int↑ GetValue() ↓{ throw new System.Exception(); }↑↑
                }
                """,
                """
                class C
                {
                    public ref
                        int
                        GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_width_stops_after_deindenting_underlying_type_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public ↓ref
                                        int↑ GetValue() ↓{ throw new System.Exception(); }↑↑
                }
                """,
                """
                class C
                {
                    public ref
                        int GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    public Task Fix_composed_whole_return_type_movement_does_not_accumulate_internal_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    static int value;
                    ↓ASCA0001↓public static ↓ref
                readonly
                int↑ M() ↓=> ref value↑;↑
                }
                """,
                """
                class C
                {
                    static int value;
                    public static
                        ref
                        readonly
                        int M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task Fix_composed_parameter_chopping_reconciles_ref_header_constraints_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    ↓ASCA0001↓public ↓ref
                readonly int↑ M<T>↓(int first, int second)↑ where T : class => ref value;↑
                }
                """,
                """
                class C
                {
                    int value;
                    public ref
                        readonly int M<T>(
                            int first,
                            int second
                        )
                            where T : class
                        => ref value;
                }
                """
            );
}

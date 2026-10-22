using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Attributes;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Fix_multiline_attribute_preserves_single_line_constructor_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public C() { }
                    [System.Obsolete(/* attribute
                 keep interior */ "old")] C(int value) { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete] public C() { }
                    [
                        System.Obsolete(/* attribute
                 keep interior */ "old")
                    ]
                    C(int value) { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_only_documentation_or_terminator_trivia_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /// <summary>
                /// Documentation stays exterior.
                /// </summary>
                [System.Obsolete] C() { } /* attached
             keep interior */
                [System.Obsolete] C(int value) => System.GC.KeepAlive(value); /* attached
             keep interior */
            }
            """
        );

    [Test]
    public Task Fix_header_only_multiline_preserves_attribute_order_interiors_and_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /// <summary>Exterior documentation.</summary>
                    [System.Obsolete(/* exact
                 interior */ "old")]

                    [System.CLSCompliant(false)] public
                C(int value) { }

                    int field;
                }↑
                """,
                """
                class C
                {
                    /// <summary>Exterior documentation.</summary>
                    [
                        System.Obsolete(/* exact
                 interior */ "old")
                    ]

                    [System.CLSCompliant(false)]
                    public
                        C(int value)
                    { }

                    int field;
                }
                """
            );

    [Test]
    public Task Fix_multiline_expression_composes_attribute_separation_and_argument_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] C() => System.GC.KeepAlive(
                 1
                  );
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C() =>
                        System.GC.KeepAlive(
                            1
                        );
                }
                """
            );

    [Test]
    public Task Fix_parameter_width_reconciles_attributes_in_extern_declaration() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public extern C(int first, int second);
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public extern C(int first, int second);
                }
                """
            );

    [Test]
    public Task Fix_attribute_boundary_comments_and_directive_remain_in_order() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] /* attached */
                #pragma warning disable CS0618
                // header
                    public
                C() { }
                #pragma warning restore CS0618
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete] /* attached */
                #pragma warning disable CS0618
                    // header
                    public
                        C()
                    { }
                #pragma warning restore CS0618
                }
                """
            );

    [Test]
    public Task Fix_argument_comment_normalization_separates_attributes_before_header_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                ↓class C : System.Exception
                {
                    [System.Obsolete] C(string text) : base(
                // message
                text) { }
                }↑
                """,
                """
                class C : System.Exception
                {
                    [System.Obsolete]
                    C(string text)
                        : base(
                            // message
                            text
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_initializer_child_block_expansion_reconciles_attributes_lists_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B
                {
                    protected B(System.Action action) { }
                }
                class C : B
                {
                    [System.Obsolete] C() : base(() => { return; }) { }
                }↑
                """,
                """
                class B
                {
                    protected B(System.Action action) { }
                }
                class C : B
                {
                    [System.Obsolete]
                    C()
                        : base(
                            () => {
                                return;
                            }
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_authored_attribute_separation_keeps_single_line_constructor_at_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete]
                            C() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C() { }
                }
                """
            );

    [Test]
    public Task Fix_block_expansion_separates_attributes_before_width_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public C(int x) { System.GC.KeepAlive(x); }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public C(int x)
                    {
                        System.GC.KeepAlive(
                            x
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_body_only_multiline_separates_attributes_at_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] C()
                    { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C()
                    { }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Attributes;

[Skip("Attribute/initializer/argument/block/arrow interior composition retained for #261/#267/#268/#259/#262/#260; re-enable when the selected child-owner interactions are reviewed. Constructor-owned exterior placement is in Syntax/ConstructorDeclaration.")]
public class Tests
{
    [Test]
    public Task Fix_multiline_attribute_preserves_single_line_constructor_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    public Task Fix_header_only_multiline_preserves_attribute_order_interiors_and_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    public Task Fix_argument_comment_normalization_separates_attributes_before_header_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    public Task Fix_block_expansion_separates_attributes_before_width_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
}

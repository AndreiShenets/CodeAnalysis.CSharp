using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class OwnershipTests
{
    [Test]
    public Task Fix_multiline_struct_separates_attribute_and_formats_supported_descendant() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] struct S
                {
                    void M() { return; }
                }↑
                """,
                """
                [System.Obsolete]
                struct S
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_preserves_argument_literal_and_code_attached_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete(/* exact
                 interior

                   stays */ @"first

                  last", false)] void M() { }
                }↑
                """,
                """
                class C
                {
                    [
                        System.Obsolete(/* exact
                 interior

                   stays */ @"first

                  last", false)
                    ]
                    void M() { }
                }
                """
            );

    [Test]
    public Task Fix_preserves_multiline_target_identifier_colon_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [return /* target
                 exact */

                  : System.Diagnostics.CodeAnalysis.MaybeNull] string M() => null;
                }↑
                """,
                """
                class C
                {
                    [return /* target
                 exact */

                  :
                        System.Diagnostics.CodeAnalysis.MaybeNull
                    ]
                    string M() => null;
                }
                """
            );

    [Test]
    public Task Fix_nameof_descendant_remains_reachable_through_attribute_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(nameof(
                 System.String))]
                struct S { }↑
                """,
                """
                [
                    System.Obsolete(nameof(
                        System.String
                    ))
                ]
                struct S { }
                """
            );

    [Test]
    public Task No_diagnostic_for_opaque_attribute_argument_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete(
              "delegated",

                   false)
            ]
            struct S { }
            """
        );

    [Test]
    public Task No_diagnostic_for_opaque_attribute_name_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.

             Obsolete
            ]
            struct S { }
            """
        );
}

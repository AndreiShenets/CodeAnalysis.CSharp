using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_short_inline_lists_regardless_of_entry_count() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.CLSCompliant(true), System.Serializable] class C { }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_single_entry_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.CLSCompliant(true)
            ]
            class C { }
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_target_and_delegated_argument_layout() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [return: System.Diagnostics.CodeAnalysis.MaybeNull] string M() => "";
                [System.Obsolete( "" )] void N() { }
            }
            """
        );

    [Test]
    public Task Fix_single_entry_physical_multiline_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.CLSCompliant(true)
                ]
                class C { }↑
                """,
                """
                [
                    System.CLSCompliant(true)
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_inline_target_keeps_one_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [return: System.Diagnostics.CodeAnalysis.MaybeNull
                        ]
                    string M() => "";
                }↑
                """,
                """
                class C
                {
                    [return:
                        System.Diagnostics.CodeAnalysis.MaybeNull
                    ]
                    string M() => "";
                }
                """
            );

    [Test]
    public Task Fix_detached_target_keeps_two_entry_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [
                return: System.Diagnostics.CodeAnalysis.MaybeNull]
                    string M() => "";
                }↑
                """,
                """
                class C
                {
                    [
                        return:
                            System.Diagnostics.CodeAnalysis.MaybeNull
                    ]
                    string M() => "";
                }
                """
            );
}

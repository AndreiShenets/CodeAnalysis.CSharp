using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

[Skip("All current test classes are temporarily skipped.")]
public class CompositionTests
{
    [Test]
    public Task Fix_root_separation_leaves_attribute_line_one_below_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                    ↓using System; [assembly: System.CLSCompliant(true)] class A { }↑
                """,
                """
                using System;
                [assembly: System.CLSCompliant(true)] class A { }
                """
            );

    [Test]
    public Task Fix_root_separation_then_attribute_line_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                    ↓using System; [assembly: System.CLSCompliant(true)] class A { }↑
                """,
                """
                using System;
                [assembly: System.CLSCompliant(true)]
                class A { }
                """
            );

    [Test]
    public Task Fix_root_placement_then_child_induced_attribute_sequence_split() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓using System; [assembly: System.CLSCompliant(true)] class A { } class B { }↑
                """,
                """
                using System;
                [assembly:
                    System.CLSCompliant(true)
                ]
                class A { }
                class B { }
                """
            );

    [Test]
    public Task Fix_first_attribute_and_later_member_preserving_compact_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓[assembly: System.CLSCompliant(true)] [module: System.CLSCompliant(true)] class A { } class B { }↑
                """,
                """
                [assembly: System.CLSCompliant(true)] [module: System.CLSCompliant(true)] class A { }
                class B { }
                """
            );

    [Test]
    public Task Fix_root_separation_precedes_attribute_width_decision() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                ↓using System; [assembly: System.CLSCompliant(true)] class A { } class B { }↑
                """,
                """
                using System;
                [assembly: System.CLSCompliant(true)] class A { }
                class B { }
                """
            );

    [Test]
    public Task Fix_root_start_composes_authored_attribute_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓using System; [assembly: CLSCompliant(true)]
                    [module: CLSCompliant(true)] class A { } class B { }↑
                """,
                """
                using System;
                [assembly: CLSCompliant(true)]
                [module: CLSCompliant(true)]
                class A { }
                class B { }
                """
            );

    [Test]
    public Task Fix_attribute_children_without_members() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓[assembly: System.CLSCompliant(true)
                    ] [module: System.CLSCompliant(true)]↑
                """,
                """
                [assembly:
                    System.CLSCompliant(true)
                ]
                [module: System.CLSCompliant(true)]
                """
            );

    [Test]
    public Task No_diagnostic_for_compact_attributes_without_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.CLSCompliant(true)] [module: System.CLSCompliant(true)]
            """
        );

    [Test]
    public Task Fix_root_placement_preserves_block_namespace_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓namespace First
                     {
                      using System; using System.Collections.Generic;
                       class A { } class B { }
                     } namespace Second { }↑
                """,
                """
                namespace First
                     {
                      using System; using System.Collections.Generic;
                       class A { } class B { }
                     }
                namespace Second { }
                """
            );

    [Test]
    public Task Fix_file_scoped_namespace_start_preserves_namespace_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System; namespace N;
                    using System.Collections.Generic; using static System.Math;
                     class A { } class B { }↑
                """,
                """
                using System;
                namespace N;
                    using System.Collections.Generic; using static System.Math;
                     class A { } class B { }
                """
            );

    [Test]
    public Task Fix_root_import_starts_preserve_delegated_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓using
                       Alias =
                          System.String; using static
                      System.Math;↑
                """,
                """
                using
                       Alias =
                          System.String;
                using static
                      System.Math;
                """
            );

    [Test]
    public Task Fix_top_level_wrappers_with_declarations_calls_and_control_flow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                    ↓int value = 1; System.Console.WriteLine(value); if (value > 0) System.Console.WriteLine(value);
                    class C { }↑
                """,
                """
                int value = 1;
                System.Console.WriteLine(value);
                if (value > 0) System.Console.WriteLine(value);
                class C { }
                """
            );

    [Test]
    public Task Fix_top_level_wrappers_compose_local_function_and_nested_blocks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                    ↓void M() { return; } { { M(); } }↑
                """,
                """
                void M() {
                    return;
                }
                {
                    {
                        M();
                    }
                }
                """
            );

    [Test]
    public Task Fix_short_and_overlong_root_entries_without_width_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓using System; using System.Collections.Generic; class C { } class UnavoidablyOverlongClassName { }↑
                """,
                """
                using System;
                using System.Collections.Generic;
                class C { }
                class UnavoidablyOverlongClassName { }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_root_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                using System.Collections.Generic;
                class UnavoidablyOverlongClassName { }
                """
            );
}

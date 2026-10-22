using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class HostTests
{
    [Test]
    public Task Fix_whole_sequence_on_otherwise_unformatted_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                   struct S { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                struct S { }
                """
            );

    [Test]
    public Task Fix_class_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                class C { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                class C { }
                """
            );

    [Test]
    public Task Fix_interface_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                interface I { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                interface I { }
                """
            );

    [Test]
    public Task Fix_record_class_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                record R;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                record R;
                """
            );

    [Test]
    public Task Fix_record_struct_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                record struct R;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                record struct R;
                """
            );

    [Test]
    public Task Fix_delegate_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                delegate void D();↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                delegate void D();
                """
            );

    [Test]
    public Task No_diagnostic_for_short_inline_host_families() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete] class C { }
            [System.Obsolete] struct S { }
            [System.Obsolete] interface I { }
            [System.Obsolete] record R;
            [System.Obsolete] record struct RS;
            [System.Obsolete] delegate void D();
            """
        );

    [Test]
    public Task Fix_field_sequence_preserves_neighbor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.NonSerialized]
                int field;

                    int neighbor;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.NonSerialized]
                    int field;

                    int neighbor;
                }
                """
            );

    [Test]
    public Task Fix_event_field_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][field: System.NonSerialized]
                event System.Action E;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [field: System.NonSerialized]
                    event System.Action E;
                }
                """
            );

    [Test]
    public Task Fix_property_sequence_without_broader_header_formatting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public
                 int P => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public
                 int P => 0;
                }
                """
            );

    [Test]
    public Task Fix_indexer_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public int this[int i] => i;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public int this[int i] => i;
                }
                """
            );

    [Test]
    public Task Fix_accessor_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int P
                    {
                        [System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                get => 0;
                    }
                }↑
                """,
                """
                class C
                {
                    int P
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        get => 0;
                    }
                }
                """
            );

    [Test]
    public Task Fix_enum_member_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                A = 1,
                    B = 2
                }↑
                """,
                """
                enum E
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    A = 1,
                    B = 2
                }
                """
            );

    [Test]
    public Task Fix_enum_declaration_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                enum E { A }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                enum E { A }
                """
            );

    [Test]
    public Task Fix_event_declaration_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                event System.Action E { add { } remove { } }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    event System.Action E { add { } remove { } }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_compact_attributed_member_families() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] int field;
                [System.Obsolete] event System.Action E;
                [System.Obsolete] int P { [System.Obsolete] get => 0; }
                [System.Obsolete] int this[int i] => i;
                [System.Obsolete] C() { }
                [System.Obsolete] ~C() { }
                [System.Obsolete] public static C operator +(C x, C y) => x;
                [System.Obsolete] public static explicit operator int(C x) => 0;
            }
            enum E { [System.Obsolete] A }
            """
        );

    [Test]
    public Task Fix_method_sequence_from_final_boundary_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                    void M() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    void M() { }
                }
                """
            );

    [Test]
    public Task Fix_constructor_sequence_preserves_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                    C() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    C() { }
                }
                """
            );

    [Test]
    public Task Fix_local_function_sequence_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                static void Local() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        static void Local() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_destructor_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                ~C() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.Diagnostics.DebuggerStepThrough]
                    ~C() { }
                }
                """
            );

    [Test]
    public Task Fix_operator_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public static C operator +(C x, C y) => x;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public static C operator +(C x, C y) => x;
                }
                """
            );

    [Test]
    public Task Fix_conversion_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public static explicit operator int(C x) => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public static explicit operator int(C x) => 0;
                }
                """
            );

    [Test]
    public Task Fix_parenthesized_lambda_sequence_preserves_first_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Func<int> f = [System.Diagnostics.DebuggerStepThrough]
                [System.Diagnostics.DebuggerNonUserCode] () => 0;
                }↑
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Diagnostics.DebuggerStepThrough]
                    [System.Diagnostics.DebuggerNonUserCode]
                    () => 0;
                }
                """
            );

    [Test]
    public Task Fix_indexer_parameter_without_bracketed_list_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int this[[System.Runtime.InteropServices.In]
                int i] => i;
                }↑
                """,
                """
                class C
                {
                    int this[[System.Runtime.InteropServices.In]
                    int i] => i;
                }
                """
            );

    [Test]
    public Task Fix_assembly_and_module_sequence_at_eof_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[assembly: System.CLSCompliant(false)][module:
                System.Security.UnverifiableCode]↑
                """,
                """
                [assembly: System.CLSCompliant(false)]
                [module:
                    System.Security.UnverifiableCode
                ]
                """
            );

    [Test]
    public Task Fix_compilation_unit_sequence_with_following_member() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System;
                [assembly: CLSCompliant(false)]
                [module: System.Security.UnverifiableCode] class C { }↑
                """,
                """
                using System;
                [assembly: CLSCompliant(false)]
                [module: System.Security.UnverifiableCode]
                class C { }
                """
            );

    [Test]
    public Task No_diagnostic_for_short_assembly_and_module_sequence_at_eof() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.CLSCompliant(false)][module: System.Security.UnverifiableCode]
            """
        );

    [Test]
    public Task Fix_preserves_exterior_grouping_and_comment_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Exterior documentation.</summary>
                ↓[System.Obsolete] /* attached
                 exact */ [System.CLSCompliant(false)]


                // next list
                [System.Serializable] // serialization

                // declaration
                   class C { }


                class Neighbor { }↑
                """,
                """
                /// <summary>Exterior documentation.</summary>
                [System.Obsolete] /* attached
                 exact */
                [System.CLSCompliant(false)]


                // next list
                [System.Serializable] // serialization

                // declaration
                class C { }


                class Neighbor { }
                """
            );

    [Test]
    public Task Fix_exterior_width_precedes_compact_method_body_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public void ExecuteWithDetailedName() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public void ExecuteWithDetailedName() { }
                }
                """
            );
}

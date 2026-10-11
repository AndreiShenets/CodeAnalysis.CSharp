using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Header;

public class Tests
{
    [Test]
    public Task Fix_partial_defining_and_implementing_constructor_headers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                partial class C
                {
                    ↓public
                partial C(int value)
                        ;↑
                    ↓public partial
                C(int value) { }↑
                }
                """,
                """
                partial class C
                {
                    public
                        partial C(int value)
                    ;
                    public partial
                        C(int value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_extern_partial_implementation_and_defining_semicolons() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                partial class C
                {
                    ↓public partial C()
                        ;↑
                    ↓public extern
                partial C()
                        ;↑
                }
                """,
                """
                partial class C
                {
                    public partial C()
                    ;
                    public extern
                        partial C()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_struct_and_interface_static_constructors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S
                {
                    ↓public
                S() { }↑
                    ↓static
                S() { }↑
                }
                interface I
                {
                    ↓static
                I() { }↑
                }
                """,
                """
                struct S
                {
                    public
                        S()
                    { }
                    static
                        S()
                    { }
                }
                interface I
                {
                    static
                        I()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_record_copy_and_primary_type_secondary_constructors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record R(int Value)
                {
                    ↓protected
                R(R other) { Value = other.Value; }↑
                    ↓public
                R() : this(0) { }↑
                }
                class C(int value)
                {
                    ↓public
                C() : this(0) { }↑
                }
                record struct S(int Value)
                {
                    ↓public
                S() : this(0) { }↑
                }
                """,
                """
                record R(int Value)
                {
                    protected
                        R(R other)
                    {
                        Value = other.Value;
                    }
                    public
                        R()
                        : this(0)
                    { }
                }
                class C(int value)
                {
                    public
                        C()
                        : this(0)
                    { }
                }
                record struct S(int Value)
                {
                    public
                        S()
                        : this(0)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_protected_parameter_opener_and_header_comment_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓public /* access */

                /* name
                  detail */ C // parameters

                (int x,
                int y) { }↑
                }
                """,
                """
                class C
                {
                    public /* access */
                        /* name
                          detail */
                        C // parameters
                        (
                            int x,
                            int y
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_name_width_skips_empty_list_in_bodyless_constructor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class LongConstructorName
                {
                    ↓public extern LongConstructorName();↑
                }
                """,
                """
                class LongConstructorName
                {
                    public extern
                        LongConstructorName();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_unavoidable_name_width_without_modifiers() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class LongConstructorName
                {
                    LongConstructorName()
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_generated_constructor() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            // <auto-generated/>
            class C
            {
             public
            C() : base() { System.Console.WriteLine(0); }
            }
            """
        );

    [Test]
    public Task Fix_width_chops_parameters_then_moves_name_recalculating_list_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class LongConstructorName
                {
                    ↓public LongConstructorName(int first, int second) : base() { }↑
                }
                """,
                """
                class LongConstructorName
                {
                    public
                        LongConstructorName(
                            int first,
                            int second
                        )
                        : base()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_parameter_width_then_initializer_and_arrow_placement_in_one_application() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    ↓public C(int first, int second, int third) : base() => // body
                        System.GC.KeepAlive(this);↑
                }
                """,
                """
                class C
                {
                    public C(
                        int first,
                        int second,
                        int third
                    )
                        : base()
                        => // body
                            System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_extern_header_and_guarded_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                 ↓public

                extern
                C()

                         /* terminator */ ;↑
                }
                """,
                """
                class C
                {
                    public
                        extern
                        C()
                    /* terminator */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_continued_name_parameters_and_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                 C(
                int value
                ) { }↑
                }
                """,
                """
                class C
                {
                    public
                        C(
                            int value
                        )
                    { }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class CompositionTests
{
    [Test]
    public Task Fix_attribute_expansion_rebaselines_method_parameters_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M([System.Runtime.InteropServices.In,
                System.Runtime.InteropServices.Out] ref int value) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        [
                            System.Runtime.InteropServices.In,
                            System.Runtime.InteropServices.Out
                        ]
                        ref int value
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_detached_parameter_target_recalculates_two_level_entry_offset() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M([
                param: System.Runtime.InteropServices.In] int value) { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        [
                            param:
                                System.Runtime.InteropServices.In
                        ]
                        int value
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_attribute_exterior_rebaselines_generic_method_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<[A]
                T>() where T : class { }
                }
                class AAttribute : System.Attribute { }↑
                """,
                """
                class C
                {
                    void M<
                        [A]
                        T
                    >()
                        where T : class
                    { }
                }
                class AAttribute : System.Attribute { }
                """
            );

    [Test]
    public Task Fix_attribute_expansion_rebaselines_struct_type_parameter() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<[A(
                  1)] T> { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(int value) { }
                }↑
                """,
                """
                struct S<
                    [
                        A(
                  1)
                    ]
                    T
                > { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(int value) { }
                }
                """
            );

    [Test]
    public Task Fix_constructor_parameter_attribute_reconciles_initializer_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    C([System.Runtime.InteropServices.In]
                int value) : base() => System.GC.KeepAlive(value);
                }↑
                """,
                """
                class C
                {
                    C(
                        [System.Runtime.InteropServices.In]
                        int value
                    )
                        : base()
                        => System.GC.KeepAlive(value);
                }
                """
            );

    [Test]
    public Task Fix_delegate_parameter_attribute_without_broader_host_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D([System.Runtime.InteropServices.In]
                int value);↑
                """,
                """
                delegate void D(
                    [System.Runtime.InteropServices.In]
                    int value
                );
                """
            );

    [Test]
    public Task Fix_lambda_parameter_attribute_with_actual_list_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Func<int, int> f = ([System.Runtime.InteropServices.In]
                int value) => value;
                }↑
                """,
                """
                class C
                {
                    System.Func<int, int> f = (
                        [System.Runtime.InteropServices.In]
                        int value
                    ) => value;
                }
                """
            );

    [Test]
    public Task Fix_extension_receiver_and_type_parameter_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<[A]
                T>([System.Runtime.InteropServices.In]
                T value)
                    {
                    }
                }
                class AAttribute : System.Attribute { }↑
                """,
                """
                static class Extensions
                {
                    extension<
                        [A]
                        T
                    >(
                        [System.Runtime.InteropServices.In]
                        T value
                    )
                    {
                    }
                }
                class AAttribute : System.Attribute { }
                """
            );
}

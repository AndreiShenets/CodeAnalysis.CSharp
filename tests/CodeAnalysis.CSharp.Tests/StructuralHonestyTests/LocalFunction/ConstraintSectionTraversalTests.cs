using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

[Skip("All current test classes are temporarily skipped.")]
public class ConstraintSectionTraversalTests
{
    [Test]
    public Task Fix_parameter_attribute_descendants_compose_with_local_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T>([A(nameof(
                System.String))] int value) where T : class { }
                    }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>(
                            [
                                A(nameof(
                                    System.String
                                ))
                            ]
                            int value
                        )
                            where T : class { }
                    }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_body_child_and_attributes_remove_section_width_pressure_before_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete] System.Action Local<T>() where T : class => () => { return; };
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        System.Action Local<T>() where T : class => () => {
                            return;
                        };
                    }
                }
                """
            );

    [Test]
    public Task Fix_nested_constrained_and_unconstrained_locals_keep_independent_phases() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Outer<T>() where T : class { void Inner<U, V>() where U : class,
                new() where V : class { }
                            void Plain<W>(
                W value) { }
                        }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Outer<T>() where T : class {
                            void Inner<U, V>()
                                where U
                                    : class,
                                    new()
                                where V : class { }
                            void Plain<W>(
                                W value
                            ) { }
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_return_child_normalization_precedes_local_list_width_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class C
                {
                    int value;
                    void M()
                    {
                        ref /* result
                        comment has a long final line */ readonly int Local<T>(int arg) where T : class => ref value;
                    }
                }↑
                """,
                """
                class C
                {
                    int value;
                    void M()
                    {
                        ref /* result
                        comment has a long final line */
                            readonly int Local<T>(int arg)
                                where T : class => ref value;
                    }
                }
                """
            );

    [Test]
    public Task Fix_type_parameter_attribute_descendants_compose_with_local_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<[A(nameof(
                System.String))] T>() where T : class { }
                    }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<
                            [
                                A(nameof(
                                    System.String
                                ))
                            ]
                            T
                        >()
                            where T : class { }
                    }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );
}

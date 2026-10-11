using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class TraversalTests
{
    [Test]
    public Task Fix_nested_constrained_type_applies_its_own_generic_width_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class
                {
                    class Nested<TFirstParameterName, TSecondParameterName>
                        where TFirstParameterName : class
                    { }
                }↑
                """,
                """
                class C<T>
                    where T : class
                {
                    class Nested<
                        TFirstParameterName,
                        TSecondParameterName
                    >
                        where TFirstParameterName : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_nested_methods_stop_at_their_own_sufficient_width_step() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class
                {
                    void M<U>(int value) where U : class { }

                    void N<V>() where V : class, System.IDisposable, new() { }
                }↑
                """,
                """
                class C<T>
                    where T : class
                {
                    void M<U>(int value) where U : class
                    { }

                    void N<V>()
                        where V
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_local_functions_settle_their_own_sections_and_preserve_constraint_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                ↓class C
                {
                    void Outer<T>() where T : class
                    {
                        void Local<U>(int first, int second) where U : class, new() { }

                        void Opaque<V>() where V : System.Collections.Generic.IEnumerable<

                  int> { }
                    }
                }↑
                """,
                """
                class C
                {
                    void Outer<T>() where T : class
                    {
                        void Local<U>(int first, int second)
                            where U : class, new() { }

                        void Opaque<V>()
                            where V
                                : System.Collections.Generic.IEnumerable<

                  int> { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_unconstrained_nested_hosts_still_format_their_declaration_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class
                {
                    delegate void D(int first, int second);

                    class Nested<TFirstParameterName, TSecondParameterName> { }
                }↑
                """,
                """
                class C<T>
                    where T : class
                {
                    delegate void D(
                        int first,
                        int second
                    );

                    class Nested<
                        TFirstParameterName,
                        TSecondParameterName
                    > { }
                }
                """
            );

    [Test]
    public Task Fix_parameter_attribute_descendant_argument_list_in_constrained_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class
                {
                    void M<U>([A(nameof(
                C<T>))] int value) where U : class { }
                }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value)
                    { }
                }
                """,
                """
                class C<T>
                    where T : class
                {
                    void M<U>(
                        [A(nameof(
                            C<T>
                        ))] int value
                    )
                        where U : class
                    { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_type_parameter_attribute_descendant_argument_list_in_constrained_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<[A(nameof(
                System.String))] T> where T : class
                { }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value)
                    { }
                }
                """,
                """
                class C<
                    [A(nameof(
                        System.String
                    ))] T
                >
                    where T : class
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value)
                    { }
                }
                """
            );
}

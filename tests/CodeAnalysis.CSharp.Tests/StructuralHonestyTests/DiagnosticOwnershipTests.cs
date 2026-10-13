using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests;

public class DiagnosticOwnershipTests
{
    [Test]
    public Task Fix_parent_expansion_preserves_original_diagnostic_locations_through_nested_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T, U, V> where T : class where U : class where V : class
                {
                    class Nested
                    {
                        ↓public
                Nested() { }↑
                        string Value => nameof↓(
                T)↑;
                    }
                }↑
                """,
                """
                struct S<T, U, V>
                    where T : class
                    where U : class
                    where V : class
                {
                    class Nested
                    {
                        public
                            Nested()
                        { }
                        string Value => nameof(
                            T
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_method_keeps_body_descendants_grouped_through_unformatted_statements() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S
                {
                    ↓void M()
                    {
                        if (true)
                            System.GC.KeepAlive(
                this);
                    }↑
                }
                """,
                """
                struct S
                {
                    void M()
                    {
                        if (true)
                            System.GC.KeepAlive(
                                this
                            );
                    }
                }
                """
            );

    [Test]
    public Task Diagnostic_for_each_constructor_without_a_containing_struct_diagnostic() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S
            {
                ↓public
            S() { }↑
                ↓static
            S() { }↑
            }
            """
        );

    [Test]
    public Task Fix_struct_header_and_constructor_report_independent_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T>
                where T : class
                {
                    ↓public
                S() { }↑
                }↑
                """,
                """
                struct S<T>
                    where T : class
                {
                    public
                        S()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_supported_method_inside_unsupported_nested_class_is_independent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct Outer<T> where T : class
                {
                    class Inner
                    {
                        ↓void M() { return; }↑
                    }
                }
                """,
                """
                struct Outer<T> where T : class
                {
                    class Inner
                    {
                        void M()
                        {
                            return;
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_partial_constructor_definition_in_struct_keeps_its_own_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                partial struct S
                {
                    ↓public partial S(int value)

                         ;↑
                    public partial S(int value) { }
                }
                """,
                """
                partial struct S
                {
                    public partial S(int value)
                    ;
                    public partial S(int value) { }
                }
                """
            );
}

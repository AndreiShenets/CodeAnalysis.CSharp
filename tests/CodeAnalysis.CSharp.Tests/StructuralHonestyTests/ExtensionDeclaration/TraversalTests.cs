using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

public class TraversalTests
{
    [Test]
    public Task Fix_constrained_method_and_nested_local_function_keep_independent_width_decisions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T>(T value) where T : class
                    {
                        public void M<U>() where U : class,
                new()
                        {
                            void Local<TFirstParameterName, TSecondParameterName>() { }
                        }
                    }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class
                    {
                        public void M<U>()
                            where U
                                : class,
                                new()
                        {
                            void Local<
                                TFirstParameterName,
                                TSecondParameterName
                            >() { }
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_compilation_unit_absorbs_method_and_local_clauses_under_unconstrained_extension() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension(string value)
                    {
                        public void M()
                        {
                            void Local<U>()
                                where U : class,
                new() { }
                        }
                    }
                }↑
                """,
                """
                static class Extensions
                {
                    extension(string value)
                    {
                        public void M()
                        {
                            void Local<U>()
                                where U
                                    : class,
                                    new() { }
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_supported_descendants_through_opaque_property_keep_property_layout() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T>(T value) where T : class
                    {
                        public  int
                P { get { return 1; } }
                    }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class
                    {
                        public  int
                P { get {
                            return 1;
                        } }
                    }
                }
                """
            );

    [Test]
    public Task Diagnostic_for_single_parent_only_section_violation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓static class Extensions
            {
                extension<T>(T value)
            where T : class
                { }
            }↑
            """
        );
}

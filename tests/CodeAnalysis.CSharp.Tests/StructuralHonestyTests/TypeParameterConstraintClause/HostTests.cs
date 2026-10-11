using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class HostTests
{
    [Test]
    public Task Fix_struct_section_indentation_preserves_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S<T>
                  ↓where T : class,
                new()↑  { }
                """,
                """
                struct S<T>
                    where T
                        : class,
                        new()  { }
                """
            );

    [Test]
    public Task Fix_interface_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface I<T>
                    ↓where T : class,
                new()↑
                { }
                """,
                """
                interface I<T>
                    where T
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_record_class_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record class R<T>
                    ↓where T : class,
                new()↑;
                """,
                """
                record class R<T>
                    where T
                        : class,
                        new();
                """
            );

    [Test]
    public Task Fix_record_struct_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record struct R<T>
                    ↓where T : class,
                new()↑;
                """,
                """
                record struct R<T>
                    where T
                        : class,
                        new();
                """
            );

    [Test]
    public Task Fix_record_clause_in_nested_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N
                {
                    record R<T>
                        ↓where T : class,
                new()↑;
                }
                """,
                """
                namespace N
                {
                    record R<T>
                        where T
                            : class,
                            new();
                }
                """
            );

    [Test]
    public Task Fix_delegate_clause_preserves_standalone_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D<T>()
                    ↓where T : class,
                new()↑

                  ;
                """,
                """
                delegate void D<T>()
                    where T
                        : class,
                        new()

                  ;
                """
            );

    [Test]
    public Task Fix_extension_block_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value)
                        ↓where T : class,
                System.IDisposable↑
                    {
                        public void DisposeNow() => value.Dispose();
                    }
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T
                            : class,
                            System.IDisposable
                    {
                        public void DisposeNow() => value.Dispose();
                    }
                }
                """
            );

    [Test]
    public Task Fix_local_function_section_preserves_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        void Local<T>() where T : class,
                new() { }
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>()
                            where T
                                : class,
                                new() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_abstract_method_clause_and_first_header_token_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract void M<T>() where T : class,
                new()
                        ;↑
                }
                """,
                """
                abstract class C
                {
                    public abstract void M<T>()
                        where T
                            : class,
                            new()
                    ;
                }
                """
            );

    [Test]
    public Task Fix_partial_semicolon_only_method_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                partial class C
                {
                    ↓partial void M<T>() where T : class,
                new();↑
                }
                """,
                """
                partial class C
                {
                    partial void M<T>()
                        where T
                            : class,
                            new();
                }
                """
            );

    [Test]
    public Task Fix_extern_semicolon_only_method_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static extern void M<T>() where T : class,
                new();↑
                }
                """,
                """
                class C
                {
                    public static extern void M<T>()
                        where T
                            : class,
                            new();
                }
                """
            );
}

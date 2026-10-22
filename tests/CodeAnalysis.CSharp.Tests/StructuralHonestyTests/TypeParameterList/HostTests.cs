using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterList;

[Skip("All current test classes are temporarily skipped.")]
public class HostTests
{
    [Test]
    public Task Fix_single_entry_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<
                T>
                { }↑
                """,
                """
                class C<
                    T
                >
                { }
                """
            );

    [Test]
    public Task Fix_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T,
                U>
                { }↑
                """,
                """
                struct S<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_variant_interface() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<in  T,
                out U>
                { }↑
                """,
                """
                interface I<
                    in  T,
                    out U
                >
                { }
                """
            );

    [Test]
    public Task Fix_record_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record class R<T,
                U>;↑
                """,
                """
                record class R<
                    T,
                    U
                >;
                """
            );

    [Test]
    public Task Fix_record_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T,
                U>;↑
                """,
                """
                record struct R<
                    T,
                    U
                >;
                """
            );

    [Test]
    public Task Fix_delegate() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<in T,
                out U>();↑
                """,
                """
                delegate void D<
                    in T,
                    out U
                >();
                """
            );

    [Test]
    public Task Fix_method_with_parent_established_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T,
                U>()
                    { }
                }↑
                """,
                """
                class C
                {
                    void M<
                        T,
                        U
                    >()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_semicolon_only_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                    void M<T,
                U>();
                }↑
                """,
                """
                interface I
                {
                    void M<
                        T,
                        U
                    >();
                }
                """
            );

    [Test]
    public Task Fix_local_function_with_parent_established_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        void Local<T,
                U>()
                        { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<
                            T,
                            U
                        >()
                        { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_extension_block() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T,
                U>(System.Collections.Generic.KeyValuePair<T, U> value)
                    { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<
                        T,
                        U
                    >(System.Collections.Generic.KeyValuePair<T, U> value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_detached_class_opener_preserves_parent_established_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                    <T,
                U>
                { }↑
                """,
                """
                class C
                    <
                        T,
                        U
                    >
                { }
                """
            );

    [Test]
    public Task Fix_continued_name_uses_one_flat_header_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class
                    C<T,
                U>
                { }↑
                """,
                """
                class
                    C<
                        T,
                        U
                    >
                { }
                """
            );

    [Test]
    public Task Fix_successive_header_breaks_do_not_accumulate_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓public
                    delegate
                    void
                    D
                    <T,
                U>();↑
                """,
                """
                public
                    delegate
                    void
                    D
                    <
                        T,
                        U
                    >();
                """
            );

    [Test]
    public Task Fix_nested_detached_list_uses_structural_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓namespace N
                {
                    class Outer
                    {
                        class Inner
                            <T,
                U>
                        { }
                    }
                }↑
                """,
                """
                namespace N
                {
                    class Outer
                    {
                        class Inner
                            <
                                T,
                                U
                            >
                        { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_implicit_record_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record R<T,
                U>;↑
                """,
                """
                record R<
                    T,
                    U
                >;
                """
            );

    [Test]
    public Task Fix_continued_method_name_uses_parent_established_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void
                        M<T,
                U>()
                    { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        M<
                            T,
                            U
                        >()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_detached_method_list_keeps_flat_continuation_after_continued_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public static void
                        M
                        <T,
                U>()
                    { }
                }↑
                """,
                """
                class C
                {
                    public static void
                        M
                        <
                            T,
                            U
                        >()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_file_scoped_namespace_does_not_add_a_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓namespace N;

                class C<T,
                U>
                { }↑
                """,
                """
                namespace N;

                class C<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_short_inline_lists_in_all_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T> { }
            struct S<T, U> { }
            interface I<in T, out U> { void M<V>(); }
            record R<T>;
            record struct RS<T>;
            delegate void D<T, U, V>();
            static class Extensions
            {
                extension<T>(System.Collections.Generic.List<T> value)
                { }
            }
            class Host
            {
                void M<T, U>()
                {
                    void Local<V>() { }
                }
            }
            """
        );
}

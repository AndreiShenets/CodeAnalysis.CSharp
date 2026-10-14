using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

public class CompositionTests
{
    [Test]
    public Task Fix_multiline_receiver_places_section_without_moving_body_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension<T>↓(
                T value)↑ where T : class  { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(
                        T value
                    )
                        where T : class  { }
                }
                """
            );

    [Test]
    public Task Fix_three_clauses_expand_by_count_without_expanding_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T, U, V>((T, U, V) value) where T : class where U : class where V : class { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U, V>((T, U, V) value)
                        where T : class
                        where U : class
                        where V : class { }
                }
                """
            );

    [Test]
    public Task Fix_authored_sibling_break_expands_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T, U>((T, U) value) where T : class
                        where U : class { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T : class
                        where U : class { }
                }
                """
            );

    [Test]
    public Task Fix_sibling_after_canonical_continuation_uses_common_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension<T, U>((T, U) value)
                        where T
                            : class,
                            new() ↓where U : class,
                new()↑ { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T
                            : class,
                            new()
                        where U
                            : class,
                            new() { }
                }
                """
            );

    [Test]
    public Task Fix_detached_generic_list_and_attached_receiver_keep_section_at_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension
                        ↓<T,
                U>↑↓(
                (T, U) value)↑ ↓where T : class,
                new()↑  { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension
                        <
                            T,
                            U
                        >(
                            (T, U) value
                        )
                        where T
                            : class,
                            new()  { }
                }
                """
            );

    [Test]
    public Task Fix_detached_receiver_in_nested_namespace_preserves_opener_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N
                {
                    static class Extensions
                    {
                        ↓ASCA0001↓extension<T>
                            ↓(
                T value)↑ where T : class { }↑
                    }
                }
                """,
                """
                namespace N
                {
                    static class Extensions
                    {
                        extension<T>
                            (
                                T value
                            )
                            where T : class { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_multiline_type_parameters_expand_section_with_inline_receiver() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N;
                static class Extensions
                {
                    ↓ASCA0001↓extension↓<T,
                U>↑((T, U) value) where T : class where U : struct { }↑
                }
                """,
                """
                namespace N;
                static class Extensions
                {
                    extension<
                        T,
                        U
                    >((T, U) value)
                        where T : class
                        where U : struct { }
                }
                """
            );

    [Test]
    public Task Fix_clause_owned_joins_and_guarded_constraints_use_placed_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓ASCA0001↓extension<T, U>((T, U) value) ↓where T
                :

                class, new()↑ ↓where U
                : // guard
                class, new()↑ { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T
                            : class,
                            new()
                        where U
                            : // guard
                            class,
                            new() { }
                }
                """
            );
}

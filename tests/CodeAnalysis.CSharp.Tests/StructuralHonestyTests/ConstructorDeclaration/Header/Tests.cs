using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Header;

[Skip("Historical child-interior composition (#264/#260/#259), outside #272's constructor-only scope. Re-enable only in a separately reviewed child-owner interaction. Constructor-owned layout is in Syntax/ConstructorDeclaration.")]
public class Tests
{
    [Test]
    public Task Fix_parameter_width_then_initializer_and_arrow_placement_in_one_application() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓class C
                {
                    public C(int first, int second, int third) : base() => // body
                        System.GC.KeepAlive(this);
                }↑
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
                            System.GC.KeepAlive(
                                this
                            );
                }
                """
            );

    [Test]
    public Task Fix_continued_name_parameters_and_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                 C(
                int value
                ) { }
                }↑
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

    [Test]
    public Task Fix_width_chops_parameters_then_moves_name_recalculating_list_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                ↓class LongConstructorName
                {
                    public LongConstructorName(int first, int second) : base() { }
                }↑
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
    public Task Fix_parameter_width_includes_bodyless_semicolon_comment_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓class C
                {
                    public extern C(int value); // This attached comment remains overlong.
                }↑
                """,
                """
                class C
                {
                    public extern C(
                        int value
                    ); // This attached comment remains overlong.
                }
                """
            );
}

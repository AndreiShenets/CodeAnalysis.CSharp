using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ScopedType;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ScopedTypeSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30
        )
    ]
    public Task Fix_whole_type_moves_below_scoped_after_the_declarator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    int f;

                    void M()
                    {
                        ↓scoped ref readonly int alias = ref f↑;
                    }
                }
                """,
                """
                class C
                {
                    int f;

                    void M()
                    {
                        scoped
                            ref readonly int
                            alias = ref f;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ScopedTypeSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 26
        )
    ]
    public Task Fix_ref_type_splits_its_underlying_type_after_moving_below_scoped() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    int f;

                    void M()
                    {
                        ↓scoped ref readonly int alias = ref f↑;
                    }
                }
                """,
                """
                class C
                {
                    int f;

                    void M()
                    {
                        scoped
                            ref readonly
                            int
                            alias = ref f;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ScopedTypeSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 20
        )
    ]
    public Task Fix_extreme_width_chops_every_part_flat_below_scoped() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    int f;

                    void M()
                    {
                        ↓scoped ref readonly int alias = ref f↑;
                    }
                }
                """,
                """
                class C
                {
                    int f;

                    void M()
                    {
                        scoped
                            ref
                            readonly
                            int
                            alias =
                                ref f;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ScopedTypeSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_value_move_below_equals_keeps_scoped_type_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        scoped System.Span<int> first ↓= default↑;

                        scoped ↓System
                            .Span<int>↑ joined ↓= default↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        scoped System.Span<int> first =
                            default;

                        scoped System.Span<int> joined =
                            default;
                    }
                }
                """
            );
}

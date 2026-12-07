using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefType;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 25
        )
    ]
    public Task Fix_deindentation_satisfies_parent_width_without_moving_the_method_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    public ↓ref
                                        int↑ GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """,
                """
                class C
                {
                    public ref
                        int GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 18
        )
    ]
    public Task Fix_continued_ref_type_moves_underlying_type_then_readonly_flat_below_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                abstract class C
                {
                    public
                        abstract
                        ↓ref decimal↑
                        M();

                    public
                        abstract
                        ↓ref readonly int↑
                        N();
                }
                """,
                """
                abstract class C
                {
                    public
                        abstract
                        ref
                        decimal
                        M();

                    public
                        abstract
                        ref
                        readonly
                        int
                        N();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 18
        )
    ]
    public Task Fix_indentation_crossing_width_limit_moves_underlying_type_below_readonly() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                abstract class C
                {
                    public
                        abstract
                        ↓ref
                readonly int↑
                        M();
                }
                """,
                """
                abstract class C
                {
                    public
                        abstract
                        ref
                        readonly
                        int
                        M();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 24
        )
    ]
    public Task Fix_host_moves_whole_ref_type_after_name_and_ref_type_keeps_fitting_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                interface I
                {
                    ↓public ref readonly int M();↑
                }
                """,
                """
                interface I
                {
                    public
                        ref readonly int
                        M();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 16
        )
    ]
    public Task Fix_ref_type_parts_move_right_to_left_below_a_leading_modifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                interface I
                {
                    ↓public ref readonly int M();↑
                }
                """,
                """
                interface I
                {
                    public
                        ref
                        readonly
                        int
                        M();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 15
        )
    ]
    public Task Fix_readonly_stays_after_host_leading_ref_not_wider_than_one_indent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                interface I
                {
                    ↓ref readonly int M();↑
                }
                """,
                """
                interface I
                {
                    ref readonly
                        int
                        M();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            IndentSize = 2,
            MaxLineLength = 13
        )
    ]
    public Task Fix_readonly_moves_after_host_leading_ref_wider_than_one_indent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithIndentSize(2)
            .WithMaxLineLength(13)
            .VerifyAsync(
                """
                interface I
                {
                  ↓ref readonly int M();↑
                }
                """,
                """
                interface I
                {
                  ref
                    readonly
                    int
                    M();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_value_move_below_equals_keeps_ref_type_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M(ref System.Span<int> x)
                    {
                        ref System.Span<int> joined ↓= ref x↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(ref System.Span<int> x)
                    {
                        ref System.Span<int> joined =
                            ref x;
                    }
                }
                """
            );
}

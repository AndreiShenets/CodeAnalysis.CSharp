using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FieldDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 51
        )
    ]
    public Task Fix_field_attribute_separation_precedes_lambda_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(51)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] System.Func<int> f = [System.Obsolete] () => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f = [System.Obsolete] () => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 45,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_width_splits_attribute_sequence_without_expanding_short_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.NonSerialized] public int Value;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.NonSerialized]
                    public int Value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_declaration_start_moves_first_and_stops_when_modifier_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static readonly int Value;↑
                }
                """,
                """
                class C
                {
                    public static readonly
                        int Value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_modifiers_move_right_to_left_one_by_one_until_header_lines_fit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static readonly int Value;↑

                    ↓protected internal static int Count;↑
                }
                """,
                """
                class C
                {
                    public static
                        readonly
                        int Value;

                    protected
                        internal
                        static
                        int Count;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 38
        )
    ]
    public Task Fix_initializer_split_precedes_header_movement_and_suffices() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class C
                {
                    public static int LongMemberName ↓= 1↑;
                }
                """,
                """
                class C
                {
                    public static int LongMemberName =
                        1;
                }
                """
            );
}

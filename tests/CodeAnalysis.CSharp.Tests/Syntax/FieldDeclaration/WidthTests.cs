using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FieldDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(FieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 41
    )]
    public Task Fix_field_attribute_separation_precedes_lambda_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] System.Func<int> f =
                        [System.Obsolete]
                        () => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f =
                        [System.Obsolete]
                        () => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 45,
        Items = ItemCount.Multiple
    )]
    public Task Fix_width_splits_attribute_sequence_without_expanding_short_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(FieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task No_diagnostic_for_overlong_modifier_and_declaration_line_without_attributes() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    public static readonly int ExceptionallyLongUnbreakableFieldName;
                }
                """
            );
}

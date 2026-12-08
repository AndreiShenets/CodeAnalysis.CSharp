using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameter;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 32,
        Items = ItemCount.Single
    )]
    public Task Fix_entry_line_one_above_width_splits_exterior_before_attribute_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C↓<
                    [A(nameof(System.String))] T,
                    U
                >↑
                { }

                class AAttribute
                    : System.Attribute
                {
                    public AAttribute(
                        string value
                    )
                    { }
                }
                """,
                """
                class C<
                    [A(nameof(System.String))]
                    T,

                    U
                >
                { }

                class AAttribute
                    : System.Attribute
                {
                    public AAttribute(
                        string value
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple
    )]
    public Task Fix_entry_line_over_50_splits_attribute_and_adds_blank_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓<
                    TFirst,
                    [A("Long enough to exceed 50 columns in total")] TSecond
                >↑
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                class C<
                    TFirst,

                    [A("Long enough to exceed 50 columns in total")]
                    TSecond
                >
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 33,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_entry_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C<
                    [A(nameof(System.String))] T,
                    U
                >
                { }

                class AAttribute
                    : System.Attribute
                {
                    public AAttribute(
                        string value
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Single
    )]
    public Task Fix_inline_entry_leaves_following_parameter_width_to_parameter_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                record R<[A] T>↓(int First, int Second)↑;

                class AAttribute
                    : System.Attribute;
                """,
                """
                record R<[A] T>(
                    int First,
                    int Second
                );

                class AAttribute
                    : System.Attribute;
                """
            );
}

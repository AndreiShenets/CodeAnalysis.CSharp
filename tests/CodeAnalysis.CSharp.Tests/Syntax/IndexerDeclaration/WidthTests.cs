using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IndexerDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 27
    )]
    public Task Fix_whole_compact_arrow_moves_before_name_component() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int this[int i] => i;↑
                }
                """,
                """
                class C
                {
                    public int this[int i]
                        => i;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    public Task Fix_name_component_moves_with_attached_bracket_list_and_stops_when_prefix_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public virtual int this[int index, int other]
                    {
                        get => 0;
                    }↑
                }
                """,
                """
                class C
                {
                    public virtual int
                        this[int index, int other]
                    {
                        get => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IndexerDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 16
    )]
    public Task Fix_name_type_and_modifiers_move_right_to_left_with_exhausted_name_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓protected abstract int this[int i]
                    {
                        get;
                    }↑
                }
                """,
                """
                abstract class C
                {
                    protected
                        abstract
                        int
                        this[int i]
                    {
                        get;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ExplicitInterfaceSpecifierSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 28
    )]
    public Task Fix_moves_initially_inline_specifier_this_and_bracket_list_together() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                interface I
                {
                    int this[int i] { get; }
                }

                class C : I
                {
                    ↓System.Int32 I.this[int i]
                    {
                        get => i;
                    }↑
                }
                """,
                """
                interface I
                {
                    int this[int i] { get; }
                }

                class C : I
                {
                    System.Int32
                        I.this[int i]
                    {
                        get => i;
                    }
                }
                """
            );
}

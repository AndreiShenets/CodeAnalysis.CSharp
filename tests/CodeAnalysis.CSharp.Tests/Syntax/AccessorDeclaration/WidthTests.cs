using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(AccessorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 34,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_compact_body_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    public int P
                    {
                        get => 0;
                        protected internal set { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(AccessorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 33,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_one_character_above_limit_moves_before_header_and_stops_when_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C
                {
                    public int P
                    {
                        get => 0;
                        ↓protected internal set { }↑
                    }
                }
                """,
                """
                class C
                {
                    public int P
                    {
                        get => 0;
                        protected internal set
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorDeclarationSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 26,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_then_keyword_movement_stops_when_remaining_modifiers_fit_exactly() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    public int P
                    {
                        get => 0;
                        ↓protected internal set { }↑
                    }
                }
                """,
                """
                class C
                {
                    public int P
                    {
                        get => 0;
                        protected internal
                            set
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorDeclarationSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 25,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_then_keyword_then_rightmost_modifier_use_flat_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    public int P
                    {
                        get => 0;
                        ↓protected internal set { }↑
                    }
                }
                """,
                """
                class C
                {
                    public int P
                    {
                        get => 0;
                        protected
                            internal
                            set
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorDeclarationSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_bodyless_header_moves_keyword_before_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    public int P
                    {
                        get;
                        ↓protected internal set;↑
                    }
                }
                """,
                """
                class C
                {
                    public int P
                    {
                        get;
                        protected internal
                            set;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorDeclarationSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 16
        )
    ]
    public Task No_diagnostic_for_unavoidable_modifier_width_after_all_eligible_parts_are_separated() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    public int P
                    {
                        get;
                        protected
                            internal
                            set;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(AccessorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attribute_separation_satisfies_width_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    public int P
                    {
                        get;
                        ↓[System.Obsolete] private set;↑
                    }
                }
                """,
                """
                class C
                {
                    public int P
                    {
                        get;
                        [System.Obsolete]
                        private set;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(AccessorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_preformatted_width_broken_arrow_preserves_get_and_arrow_on_same_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    int P
                    {
                        get =>
                            System.Math.Max(1, 2345678);
                    }
                }
                """
            );
}

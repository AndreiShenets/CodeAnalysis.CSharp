using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedParameterList;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 49,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_list_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                class C
                {
                    public virtual int this[int index, int other]
                    {
                        get => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 48,
        Items = ItemCount.Multiple
    )]
    public Task Fix_list_one_above_limit_chops_before_header_parts_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                class C
                {
                    public virtual int this↓[int index, int other]↑
                    {
                        get => 0;
                    }
                }
                """,
                """
                class C
                {
                    public virtual int this[
                        int index,
                        int other
                    ]
                    {
                        get => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 22,
        Items = ItemCount.Multiple
    )]
    public Task Fix_name_moves_when_prefix_through_opener_exceeds_limit_then_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(22)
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
                        this[
                            int index,
                            int other
                        ]
                    {
                        get => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Compact arrow clause moves before the bracket list chops"
    )]
    public Task Fix_compact_arrow_moves_before_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓int this[int index, int other] => 0;↑
                }
                """,
                """
                class C
                {
                    int this[
                        int index,
                        int other
                    ]
                        => 0;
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
        MaxLineLength = 40,
        Items = ItemCount.Single
    )]
    public Task Fix_overlong_multiline_opener_line_moves_name_and_list_rebaselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public System.Collections.IList this[
                        int i
                    ] => null;↑
                }
                """,
                """
                class C
                {
                    public System.Collections.IList
                        this[
                            int i
                        ] => null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 45,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Compact accessor-list expansion satisfies width before bracket chopping"
    )]
    public Task Fix_compact_accessor_list_expansion_satisfies_width_before_list_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int this[int index, int other] { get => 0; }↑
                }
                """,
                """
                class C
                {
                    public int this[int index, int other]
                    {
                        get => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Bracket list chops after compact accessor-list expansion in one fix"
    )]
    public Task Fix_list_chops_after_compact_accessor_list_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int this[int index, int other] { get => 0; }↑
                }
                """,
                """
                class C
                {
                    public int this[
                        int index,
                        int other
                    ]
                    {
                        get => 0;
                    }
                }
                """
            );
}

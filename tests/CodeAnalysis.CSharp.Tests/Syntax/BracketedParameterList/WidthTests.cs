using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedParameterList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 49,
            Items = ItemCount.Multiple
        )
    ]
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
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 48,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_list_one_above_limit_chops_before_header_parts_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 22,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_name_moves_when_prefix_through_opener_exceeds_limit_then_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_overlong_multiline_opener_line_moves_name_and_list_rebaselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
                        ]
                            => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 45,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_compact_accessor_list_expands_before_list_chops_only_if_still_over_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int this[int index, int other] { get => 0; }↑

                    ↓public int this[long index, long other, long third] { get => 0; }↑
                }
                """,
                """
                class C
                {
                    public int this[int index, int other]
                    {
                        get => 0;
                    }

                    public int this[
                        long index,
                        long other,
                        long third
                    ]
                    {
                        get => 0;
                    }
                }
                """
            );
}

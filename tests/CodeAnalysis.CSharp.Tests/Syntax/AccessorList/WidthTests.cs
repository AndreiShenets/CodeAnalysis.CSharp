using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_list_exactly_at_full_declaration_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    public int P { get; set; }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 52,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_full_declaration_width_expands_list_with_host_and_preserves_fitting_accessors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(52)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int Initialized { get => 0; set => System.GC.KeepAlive(value); }↑
                }
                """,
                """
                class C
                {
                    public int Initialized
                    {
                        get => 0;
                        set => System.GC.KeepAlive(value);
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 16,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_over_width_list_already_below_header_chops_at_its_own_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    int P
                    ↓{ get; set; }↑
                }
                """,
                """
                class C
                {
                    int P
                    {
                        get;
                        set;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 24,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comment_width_expands_fitting_code_and_keeps_comment_on_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    ↓int P { get; set; }↑ // suffix
                }
                """,
                """
                class C
                {
                    int P
                    {
                        get;
                        set;
                    } // suffix
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 32,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_exhausted_multiline_list_with_indivisible_child_content() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    public string P
                    {
                        get =>
                            "An indivisible string longer than the configured line limit";
                    }
                }
                """
            );
}

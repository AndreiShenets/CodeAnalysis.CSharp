using System;
using System.Diagnostics;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 29,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_full_line_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                System.Console.WriteLine(1);
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 28,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                System.Console.WriteLine(1);
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 27,
        Items = ItemCount.Single
    )]
    public Task Fix_full_line_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                System.Console.WriteLine↓(1)↑;
                """,
                """
                System.Console.WriteLine(
                    1
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 60,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_suffix_comment_alone_drives_stable_expansion_despite_unavoidable_overlength() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                class C
                {
                    object value =
                        new System.Tuple<int>↓(1)↑; // This retained suffix exceeds the configured maximum line length.
                }
                """,
                """
                class C
                {
                    object value =
                        new System.Tuple<int>(
                            1
                        ); // This retained suffix exceeds the configured maximum line length.
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 24,
        Items = ItemCount.Multiple
    )]
    public Task Fix_implicit_creation_width_includes_statement_prefix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    System.Version M()
                    {
                        return new↓(1, 2)↑;
                    }
                }
                """,
                """
                class C
                {
                    System.Version M()
                    {
                        return new(
                            1,
                            2
                        );
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 23,
        Items = ItemCount.Single
    )]
    public Task Fix_initializer_width_after_preformatted_parent_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                using E =
                    System.Exception;

                class C : E
                {
                    C()
                        : base↓("123456")↑
                    { }
                }
                """,
                """
                using E =
                    System.Exception;

                class C : E
                {
                    C()
                        : base(
                            "123456"
                        )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 24,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_for_unavoidable_argument_interior_width_after_chopping() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                System.Console.WriteLine(
                    "An indivisible string that remains overlong"
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_empty_list_under_width_pressure() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    object x =
                        new(  /* reserved */  );
                }
                """
            );

    // Audit #10: prediction cost roughly doubles per nesting level; 12 levels take about 0.8 s
    // today, so 14 levels exceed the budget until child predictions are reused.
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "Deeply nested compact calls"
    )]
    public async Task No_diagnostic_for_deeply_nested_compact_calls_within_time_budget()
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        await StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M(int x) => x;

                void N()
                {
                    var x = M(M(M(M(M(M(M(M(M(M(M(M(M(M(0))))))))))))));
                }
            }
            """
        );

        await Assert.That(stopwatch.Elapsed).IsLessThan(TimeSpan.FromSeconds(2));
    }
}

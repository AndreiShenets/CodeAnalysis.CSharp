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

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_joinable_argument_break_keeps_fitting_nested_call_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value)
                    {
                        Call↓(-
                            value, Inner(value, value))↑;
                    }

                    void Call(int a, int b) { }

                    int Inner(int a, int b) => a;
                }
                """,
                """
                class C
                {
                    void M(int value)
                    {
                        Call(
                            -value,
                            Inner(value, value)
                        );
                    }

                    void Call(int a, int b) { }

                    int Inner(int a, int b) => a;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 34
    )]
    public Task Fix_suppression_hop_line_keeps_fitting_arguments_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class Box
                {
                    Box? Step(int v) => this;

                    Box? M↓(Box items, int a, int b)↑
                    {
                        return ↓items.Step(1)!.Step↑↓(a + b)↑;
                    }
                }
                """,
                """
                class Box
                {
                    Box? Step(int v) => this;

                    Box? M(
                        Box items,
                        int a,
                        int b
                    )
                    {
                        return items.Step(1)
                            !.Step(a + b);
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multi_argument_list_chops_when_any_argument_exceeds_50_while_single_argument_and_50_stay_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void One(string value) { }
                void Two(int node, Func<int, int, int> selector) { }
                int SeparatorFor(int node, int left, int right) => 0;
                int InlineSeparatorFor(int node, int left, int right) => 0;

                void M(int node)
                {
                    One("012345678901234567890123456789012345678901234567890");
                    Two(node, (left, right) => SeparatorFor(node, left, right));

                    Two↓(node, (left, right) => InlineSeparatorFor(node, left, right))↑;
                }
            }
            """,
            """
            using System;

            class C
            {
                void One(string value) { }
                void Two(int node, Func<int, int, int> selector) { }
                int SeparatorFor(int node, int left, int right) => 0;
                int InlineSeparatorFor(int node, int left, int right) => 0;

                void M(int node)
                {
                    One("012345678901234567890123456789012345678901234567890");
                    Two(node, (left, right) => SeparatorFor(node, left, right));

                    Two(
                        node,
                        (left, right) => InlineSeparatorFor(node, left, right)
                    );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_or_more_arguments_over_50_chops_while_50_and_two_arguments_stay_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void Two(string a, string b) { }
                void Three(string a, string b, string c) { }

                void M()
                {
                    Two("012345678901234567890123", "012345678901234567890123");
                    Three("01234567890123", "01234567890123", "0123456789");

                    Three↓("01234567890123", "01234567890123", "01234567890")↑;
                }
            }
            """,
            """
            class C
            {
                void Two(string a, string b) { }
                void Three(string a, string b, string c) { }

                void M()
                {
                    Two("012345678901234567890123", "012345678901234567890123");
                    Three("01234567890123", "01234567890123", "0123456789");

                    Three(
                        "01234567890123",
                        "01234567890123",
                        "01234567890"
                    );
                }
            }
            """
        );
}

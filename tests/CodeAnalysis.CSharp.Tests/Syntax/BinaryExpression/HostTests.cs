using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryExpression;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_equals_value_moves_chopped_unit_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok ↓= isA && isB && isC && isD↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        isA
                        && isB
                        && isC
                        && isD;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_over_width_moves_value_below_equals_without_chopping_fitting_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    int alpha;
                    int beta;
                    int gamma;

                    void M()
                    {
                        var total ↓= alpha + beta + gamma↑;
                    }
                }
                """,
                """
                class C
                {
                    int alpha;
                    int beta;
                    int gamma;

                    void M()
                    {
                        var total =
                            alpha + beta + gamma;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 20
    )]
    public Task Fix_over_width_after_equals_move_chops_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    int a;
                    int b;
                    int c;

                    void M()
                    {
                        var total ↓= a + b + c↑;
                    }
                }
                """,
                """
                class C
                {
                    int a;
                    int b;
                    int c;

                    void M()
                    {
                        var total =
                            a
                            + b
                            + c;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_arrow_clause_moves_chopped_unit_below_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool Ok(bool isA, bool isB, bool isC, bool isD) ↓=> isA && isB && isC && isD↑;
            }
            """,
            """
            class C
            {
                bool Ok(bool isA, bool isB, bool isC, bool isD) =>
                    isA
                    && isB
                    && isC
                    && isD;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ArgumentSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_argument_chopped_unit_chops_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static void Use(bool value) { }

                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    Use↓(isA && isB && isC && isD)↑;
                }
            }
            """,
            """
            class C
            {
                static void Use(bool value) { }

                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    Use(
                        isA
                        && isB
                        && isC
                        && isD
                    );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_if_header_keeps_aligned_first_operand_and_chops_unit_with_extra_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    ↓if (isA && isB && isC && isD)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    if (isA
                        && isB
                        && isC
                        && isD
                    )
                    {
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_leading_arrow_joins_first_operand_and_unit_operators_get_extra_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool Ok(bool isA, bool isB, bool isC, bool isD)
                    ↓=> 
                        isA
                    && isB
                            && isC
                && isD↑;
            }
            """,
            """
            class C
            {
                bool Ok(bool isA, bool isB, bool isC, bool isD)
                    => isA
                        && isB
                        && isC
                        && isD;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_return_keeps_first_operand_inline_and_unit_operators_get_extra_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return ↓isA && isB && isC && isD↑;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return isA
                        && isB
                        && isC
                        && isD;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Joinable break inside a unary operand"
    )]
    public Task Fix_joinable_operand_break_keeps_binary_hosts_single_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int F(int x, int y) => x;

                void M(int a, int b)
                {
                    object v = ↓-
                        1↑ + 2;

                    F(↓-
                        a↑ + b, 1);
                }
            }
            """,
            """
            class C
            {
                int F(int x, int y) => x;

                void M(int a, int b)
                {
                    object v = -1 + 2;

                    F(-a + b, 1);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ArgumentSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_positional_multi_argument_chopped_unit_indents_operators_while_named_argument_stays_flat() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string this[int index, string text] => text;

                static void Check(int first, string csv, int rows) { }

                void M(C table, int first, int rows)
                {
                    Check(
                        first,
                        ↓"h1,h2\n"
                        + "v1,v2\n"
                        + "v3,v4\n"↑,
                        rows
                    );

                    var cell =
                        table[
                            first,
                            ↓"a"
                            + "b"↑
                        ];

                    Check(
                        first,
                        csv:
                            ↓"h1,h2\n"
                                + "v1,v2\n"↑,
                        rows
                    );
                }
            }
            """,
            """
            class C
            {
                string this[int index, string text] => text;

                static void Check(int first, string csv, int rows) { }

                void M(C table, int first, int rows)
                {
                    Check(
                        first,
                        "h1,h2\n"
                            + "v1,v2\n"
                            + "v3,v4\n",
                        rows
                    );

                    var cell =
                        table[
                            first,
                            "a"
                                + "b"
                        ];

                    Check(
                        first,
                        csv:
                            "h1,h2\n"
                            + "v1,v2\n",
                        rows
                    );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(CollectionExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_positional_multi_entry_list_hosts_indent_chopped_unit_operators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
            class MyAttrAttribute(string first, string second) : Attribute
            {
                public string Label { get; set; } = "";
            }

            class C
            {
                [MyAttr(
                    "first",
                    ↓"a"
                    + "b"↑,
                    Label =
                        "c"
                        + "d"
                )]
                void M(string first)
                {
                    string[] collection =
                        [
                            first,
                            ↓"a"
                            + "b"
                            + "c"↑,
                            "last"
                        ];

                    string[] singleCollection =
                        [
                            "a"
                            + "b"
                        ];

                    string[] array =
                        new[]
                        {
                            first,
                            ↓"a"
                            + "b"↑
                        };

                    string[] singleArray =
                        new[]
                        {
                            "a"
                            + "b"
                        };

                    var tuple =
                        (
                            first,
                            ↓"a"
                            + "b"↑
                        );

                    var namedTuple =
                        (
                            first,
                            text:
                                "a"
                                + "b"
                        );
                }
            }
            """,
            """
            using System;

            [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
            class MyAttrAttribute(string first, string second) : Attribute
            {
                public string Label { get; set; } = "";
            }

            class C
            {
                [MyAttr(
                    "first",
                    "a"
                        + "b",
                    Label =
                        "c"
                        + "d"
                )]
                void M(string first)
                {
                    string[] collection =
                        [
                            first,
                            "a"
                                + "b"
                                + "c",
                            "last"
                        ];

                    string[] singleCollection =
                        [
                            "a"
                            + "b"
                        ];

                    string[] array =
                        new[]
                        {
                            first,
                            "a"
                                + "b"
                        };

                    string[] singleArray =
                        new[]
                        {
                            "a"
                            + "b"
                        };

                    var tuple =
                        (
                            first,
                            "a"
                                + "b"
                        );

                    var namedTuple =
                        (
                            first,
                            text:
                                "a"
                                + "b"
                        );
                }
            }
            """
        );
}

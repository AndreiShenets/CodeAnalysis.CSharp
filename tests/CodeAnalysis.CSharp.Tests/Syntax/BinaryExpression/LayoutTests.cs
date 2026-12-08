using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_binary_of_every_kind() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int a, int b, bool p, bool q, object o, string s)
                {
                    var add = a + b;
                    var subtract = a - b;
                    var multiply = a * b;
                    var divide = a / b;
                    var modulo = a % b;
                    var leftShift = a << b;
                    var rightShift = a >> b;
                    var unsignedRightShift = a >>> b;
                    var logicalOr = p || q;
                    var logicalAnd = p && q;
                    var bitwiseOr = a | b;
                    var bitwiseAnd = a & b;
                    var exclusiveOr = a ^ b;
                    var equals = a == b;
                    var notEquals = a != b;
                    var lessThan = a < b;
                    var lessThanOrEqual = a <= b;
                    var greaterThan = a > b;
                    var greaterThanOrEqual = a >= b;
                    var isType = o is string;
                    var asType = o as string;
                    var coalesce = o ?? s;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_more_than_three_operands_chops_whole_unit_including_mixed_kinds() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var three = isA && isB && isC;

                    var four =
                        ↓isA && isB && isC && isD↑;

                    var mixed =
                        ↓isA && isB || isC && isD↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var three = isA && isB && isC;

                    var four =
                        isA
                        && isB
                        && isC
                        && isD;

                    var mixed =
                        isA
                        && isB
                        || isC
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
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_text_over_fifty_characters_chops_whole_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isReady, bool hasItems, bool isNotCancelled, bool isReadyForProcessing, bool hasPendingItems)
                {
                    var shortText = isReady && hasItems && isNotCancelled;

                    var longText =
                        ↓isReadyForProcessing && hasPendingItems && isNotCancelled↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isReady, bool hasItems, bool isNotCancelled, bool isReadyForProcessing, bool hasPendingItems)
                {
                    var shortText = isReady && hasItems && isNotCancelled;

                    var longText =
                        isReadyForProcessing
                        && hasPendingItems
                        && isNotCancelled;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_operand_chops_whole_unit_leaving_operand_interior_unchanged() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static bool Check(int value) => true;

                void M(bool isReady, int x)
                {
                    var ok =
                        ↓isReady && Check(
                            x
                        )↑;
                }
            }
            """,
            """
            class C
            {
                static bool Check(int value) => true;

                void M(bool isReady, int x)
                {
                    var ok =
                        isReady
                        && Check(
                            x
                        );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_break_inside_short_unit_chops_whole_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, object o, object p, string s)
                {
                    var ok =
                        ↓isA && isB↑
                        && isC;

                    var chosen =
                        ↓o ?? p
                        ?? s↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, object o, object p, string s)
                {
                    var ok =
                        isA
                        && isB
                        && isC;

                    var chosen =
                        o
                        ?? p
                        ?? s;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_lone_operator_joins_right_operand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        ↓isA
                        &&
                        isB↑;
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
                        && isB;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_misaligned_operators_align_with_first_operand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var misaligned =
                        ↓isA
                      && isB
                                && isC
                    && isD↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var misaligned =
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
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_trailing_operator_break_joins_in_every_kind() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a, int b, bool p, bool q, object o, string s)
                {
                    var add =
                        ↓a +
                        b↑;

                    var subtract =
                        ↓a -
                        b↑;

                    var multiply =
                        ↓a *
                        b↑;

                    var divide =
                        ↓a /
                        b↑;

                    var modulo =
                        ↓a %
                        b↑;

                    var leftShift =
                        ↓a <<
                        b↑;

                    var rightShift =
                        ↓a >>
                        b↑;

                    var unsignedRightShift =
                        ↓a >>>
                        b↑;

                    var logicalOr =
                        ↓p ||
                        q↑;

                    var logicalAnd =
                        ↓p &&
                        q↑;

                    var bitwiseOr =
                        ↓a |
                        b↑;

                    var bitwiseAnd =
                        ↓a &
                        b↑;

                    var exclusiveOr =
                        ↓a ^
                        b↑;

                    var equals =
                        ↓a ==
                        b↑;

                    var notEquals =
                        ↓a !=
                        b↑;

                    var lessThan =
                        ↓a <
                        b↑;

                    var lessThanOrEqual =
                        ↓a <=
                        b↑;

                    var greaterThan =
                        ↓a >
                        b↑;

                    var greaterThanOrEqual =
                        ↓a >=
                        b↑;

                    var isType =
                        ↓o is
                        string↑;

                    var asType =
                        ↓o as
                        string↑;

                    var coalesce =
                        ↓o ??
                        s↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a, int b, bool p, bool q, object o, string s)
                {
                    var add =
                        a + b;

                    var subtract =
                        a - b;

                    var multiply =
                        a * b;

                    var divide =
                        a / b;

                    var modulo =
                        a % b;

                    var leftShift =
                        a << b;

                    var rightShift =
                        a >> b;

                    var unsignedRightShift =
                        a >>> b;

                    var logicalOr =
                        p || q;

                    var logicalAnd =
                        p && q;

                    var bitwiseOr =
                        a | b;

                    var bitwiseAnd =
                        a & b;

                    var exclusiveOr =
                        a ^ b;

                    var equals =
                        a == b;

                    var notEquals =
                        a != b;

                    var lessThan =
                        a < b;

                    var lessThanOrEqual =
                        a <= b;

                    var greaterThan =
                        a > b;

                    var greaterThanOrEqual =
                        a >= b;

                    var isType =
                        o is string;

                    var asType =
                        o as string;

                    var coalesce =
                        o ?? s;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_when_comment_protects_trailing_operator() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        isA && // first
                        isB;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_unprotected_trailing_operator_moves_while_commented_one_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        ↓isA && // first
                        isB &&
                        isC↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        isA && // first
                        isB
                        && isC;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_when_comments_keep_lone_operator_alone() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        isA // left
                        && // operator
                        isB;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_blank_lines_between_operands_and_operators_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        ↓isA

                        && isB


                        && isC↑;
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
                        && isC;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_missing_whitespace_around_binary_operators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a, int b, bool p, bool q, object o, string[] s)
                {
                    var v0 = ↓a+b↑;
                    var v1 = ↓a-b↑;
                    var v2 = ↓a*b↑;
                    var v3 = ↓a/b↑;
                    var v4 = ↓a%b↑;
                    var v5 = ↓a<<b↑;
                    var v6 = ↓a>>b↑;
                    var v7 = ↓a>>>b↑;
                    var v8 = ↓a|b↑;
                    var v9 = ↓a&b↑;
                    var v10 = ↓a^b↑;
                    var v11 = ↓a==b↑;
                    var v12 = ↓a!=b↑;
                    var v13 = ↓a<b↑;
                    var v14 = ↓a<=b↑;
                    var v15 = ↓a>b↑;
                    var v16 = ↓a>=b↑;
                    var v17 = ↓p||q↑;
                    var v18 = ↓p&&q↑;
                    var v19 = ↓o??s↑;
                    var v20 = ↓(o)is string[]↑;
                    var v21 = ↓(o)as(int, int)?↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a, int b, bool p, bool q, object o, string[] s)
                {
                    var v0 = a + b;
                    var v1 = a - b;
                    var v2 = a * b;
                    var v3 = a / b;
                    var v4 = a % b;
                    var v5 = a << b;
                    var v6 = a >> b;
                    var v7 = a >>> b;
                    var v8 = a | b;
                    var v9 = a & b;
                    var v10 = a ^ b;
                    var v11 = a == b;
                    var v12 = a != b;
                    var v13 = a < b;
                    var v14 = a <= b;
                    var v15 = a > b;
                    var v16 = a >= b;
                    var v17 = p || q;
                    var v18 = p && q;
                    var v19 = o ?? s;
                    var v20 = (o) is string[];
                    var v21 = (o) as (int, int)?;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_around_binary_operators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a, int b, bool p, bool q, object o, string[] s)
                {
                    var v0 = ↓a	 +  b↑;
                    var v1 = ↓a	 -  b↑;
                    var v2 = ↓a	 *  b↑;
                    var v3 = ↓a	 /  b↑;
                    var v4 = ↓a	 %  b↑;
                    var v5 = ↓a	 <<  b↑;
                    var v6 = ↓a	 >>  b↑;
                    var v7 = ↓a	 >>>  b↑;
                    var v8 = ↓a	 |  b↑;
                    var v9 = ↓a	 &  b↑;
                    var v10 = ↓a	 ^  b↑;
                    var v11 = ↓a	 ==  b↑;
                    var v12 = ↓a	 !=  b↑;
                    var v13 = ↓a	 <  b↑;
                    var v14 = ↓a	 <=  b↑;
                    var v15 = ↓a	 >  b↑;
                    var v16 = ↓a	 >=  b↑;
                    var v17 = ↓p	 ||  q↑;
                    var v18 = ↓p	 &&  q↑;
                    var v19 = ↓o	 ??  s↑;
                    var v20 = ↓(o)	 is  string[]↑;
                    var v21 = ↓(o)	 as  string[]↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a, int b, bool p, bool q, object o, string[] s)
                {
                    var v0 = a + b;
                    var v1 = a - b;
                    var v2 = a * b;
                    var v3 = a / b;
                    var v4 = a % b;
                    var v5 = a << b;
                    var v6 = a >> b;
                    var v7 = a >>> b;
                    var v8 = a | b;
                    var v9 = a & b;
                    var v10 = a ^ b;
                    var v11 = a == b;
                    var v12 = a != b;
                    var v13 = a < b;
                    var v14 = a <= b;
                    var v15 = a > b;
                    var v16 = a >= b;
                    var v17 = p || q;
                    var v18 = p && q;
                    var v19 = o ?? s;
                    var v20 = (o) is string[];
                    var v21 = (o) as string[];
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ParenthesizedExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_parenthesized_grouping_binary_chops_when_closing_three_or_more_delimiters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool Check(int x) => x > 0;

                void M(bool flag, int[] items, int index)
                {
                    if (flag
                        && ↓(index == 0 || Check(items[index - 1]))↑
                    )
                    {
                    }

                    if (flag
                        && (index == 0 || Check(index))
                    )
                    {
                    }

                    if (index == 0 || Check(items[index - 1]))
                    {
                    }
                }
            }
            """,
            """
            class C
            {
                bool Check(int x) => x > 0;

                void M(bool flag, int[] items, int index)
                {
                    if (flag
                        && (
                            index == 0
                            || Check(items[index - 1])
                        )
                    )
                    {
                    }

                    if (flag
                        && (index == 0 || Check(index))
                    )
                    {
                    }

                    if (index == 0 || Check(items[index - 1]))
                    {
                    }
                }
            }
            """
        );
}

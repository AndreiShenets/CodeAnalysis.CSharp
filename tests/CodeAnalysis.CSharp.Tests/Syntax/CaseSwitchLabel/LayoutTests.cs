using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CaseSwitchLabel;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_separated_value_with_colon_at_label_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case 1:
                            break;

                        case
                            2
                        :
                            break;

                        case
                            3
                            + 4
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_colon_joins_back_without_keyword_break_and_separated_value_uses_label_baselines_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1

                                :↑
                            break;

                        ↓case

                  2

                                :↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case 1:
                            break;

                        case
                            2
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_value_starts_below_keyword_and_colon_uses_label_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1
                                + 2:↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case
                            1
                            + 2
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comment_after_keyword_separates_value_and_comment_before_colon_keeps_it_on_label_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case // One.
                        1:↑
                            break;

                        ↓case 2 // Two.
                                :↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case // One.
                            1
                        :
                            break;

                        case 2 // Two.
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_between_case_value_and_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(string value)
                {
                    switch (value)
                    {
                        ↓case"x":↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(string value)
                {
                    switch (value)
                    {
                        case "x":
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_between_case_value_and_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(string value)
                {
                    switch (value)
                    {
                        ↓case	 "x" :↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(string value)
                {
                    switch (value)
                    {
                        case "x":
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_expanding_parenthesized_value_places_contents_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    switch (x)
                    {
                        ↓case (1 + 2 + 3 + 4):↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int x)
                {
                    switch (x)
                    {
                        case
                            (
                                1
                                + 2
                                + 3
                                + 4
                            )
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_value_break_keeps_label_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int x;

                void M()
                {
                    switch (x)
                    {
                        case ↓-
                            1↑:
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                int x;

                void M()
                {
                    switch (x)
                    {
                        case -1:
                            break;
                    }
                }
            }
            """
        );
}

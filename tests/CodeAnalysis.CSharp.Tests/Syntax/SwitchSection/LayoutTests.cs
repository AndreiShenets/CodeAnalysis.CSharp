using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchSection;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task No_diagnostic_for_chopped_labels_at_section_baseline_and_statements_one_level_in() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case 1:
                        case 2:
                            M(value);
                            break;

                        case 3:
                            {
                                M(value);
                                break;
                            }

                        case 4:
                            {
                                M(value);
                            }

                            goto case 1;

                        case var other when other > 9:
                            if (other > 99)
                                return;

                            M(other);


                            break;

                        default:
                            return;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_compact_sections_chop_statement_below_label_and_switch_separates_them() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1: break;↑
                        ↓default: return;↑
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

                        default:
                            return;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_inline_labels_and_statements_start_own_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1: case 2: return;↑

                        ↓case 3: M(value); break;↑

                        ↓case 4:
                        case 5: return;↑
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
                        case 2:
                            return;

                        case 3:
                            M(value);
                            break;

                        case 4:
                        case 5:
                            return;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_misplaced_labels_and_statements_use_section_baselines_without_label_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1:

                case 2:

                                    M(value);
                  break;↑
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
                        case 2:
                            M(value);
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_multiline_statement_requires_blank_lines_while_single_line_statements_stay_grouped() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1:
                            M(value);
                            if (value > 0)
                                return;
                            M(value);
                            break;↑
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
                            M(value);

                            if (value > 0)
                                return;

                            M(value);
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Braced block statement"
        )
    ]
    public Task Fix_block_statement_starts_one_level_in_and_is_separated_like_any_multiline_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1: {
                                M(value);
                                break;
                            }↑

                        ↓case 2:
                        {
                                M(value);
                            }
                            break;↑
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
                            {
                                M(value);
                                break;
                            }

                        case 2:
                            {
                                M(value);
                            }

                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_standalone_comments_use_next_label_or_statement_baseline_and_colon_comment_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case 1: // One.
                    // Two.
                        case 2:
                      // Act.
                            M(value);
                  // Leave.
                            break;↑

                        ↓case 3:
                        // Scoped.
                            {
                                M(value);
                                return;
                            }↑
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
                        case 1: // One.
                        // Two.
                        case 2:
                            // Act.
                            M(value);
                            // Leave.
                            break;

                        case 3:
                            // Scoped.
                            {
                                M(value);
                                return;
                            }
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_unary_break_adds_no_blank_line_between_statements() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int M(int x)
                    {
                        ↓switch (x)
                        {
                            case 1:
                                int a = -
                                    1;
                                return a;
                            default:
                                return 0;
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    int M(int x)
                    {
                        switch (x)
                        {
                            case 1:
                                int a = -1;
                                return a;

                            default:
                                return 0;
                        }
                    }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.GotoStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(GotoStatementSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_compact_separated_and_guarded_targets() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    switch (x)
                    {
                        case 1:
                            goto case 2;

                        case 2:
                            goto
                                default;

                        case 3:
                            goto end // keep
                            ;

                        default:
                            goto end;
                    }

                end:
                    return;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GotoStatementSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_target_uses_baseline_plus_one_and_terminator_break_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    switch (x)
                    {
                        case 1:
                            ↓goto

                                    case 2
                                ;↑

                        case 2:
                            ↓goto
                            default;↑

                        case 3:
                            ↓goto end // keep
                                    ;↑

                        default:
                            ↓goto // target
                    end;↑
                    }

                end:
                    return;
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
                        case 1:
                            goto
                                case 2;

                        case 2:
                            goto
                                default;

                        case 3:
                            goto end // keep
                            ;

                        default:
                            goto // target
                                end;
                    }

                end:
                    return;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GotoStatementSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_around_target_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    switch (x)
                    {
                        case 1:
                            ↓goto  	case   2 ;↑

                        case 2:
                            ↓goto   default	;↑

                        default:
                            ↓goto	 end  ;↑
                    }

                end:
                    return;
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
                        case 1:
                            goto case 2;

                        case 2:
                            goto default;

                        default:
                            goto end;
                    }

                end:
                    return;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GotoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_semicolon_break_adds_no_blank_line_after_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(int x)
                    {
                        ↓goto end
                            ;↑
                        M(0);

                    end:
                        M(1);
                    }
                }
                """,
                """
                class C
                {
                    void M(int x)
                    {
                        goto end;
                        M(0);

                    end:
                        M(1);
                    }
                }
                """
            );
}

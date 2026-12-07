using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DefaultSwitchLabel;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(DefaultSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_inline_and_comment_guarded_colon_at_label_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        default:
                            break;
                    }

                    switch (value)
                    {
                        default // Keep.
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
            typeof(DefaultSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_colon_break_joins_and_guarded_colon_uses_label_baseline_without_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓default

                                :↑
                            break;
                    }

                    switch (value)
                    {
                        ↓default // Keep.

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
                        default:
                            break;
                    }

                    switch (value)
                    {
                        default // Keep.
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
            typeof(DefaultSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    switch (x)
                    {
                        ↓default 	:↑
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
                        default:
                            break;
                    }
                }
            }
            """
        );
}

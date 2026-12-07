using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SpreadElement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SpreadElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_compact_guarded_operand_and_multiline_operand_without_extra_level() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static int[] items = [1];

                int[] inline = [.. items, .. items];

                int[] guarded =
                    [
                        .. // keep
                            items
                    ];

                int[] multilineOperand =
                    [
                        .. new[]
                        {
                            1
                        }
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SpreadElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_operand_break_joins_with_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int[] items = [1];

                int[] values =
                    [
                        ↓..

                            items↑
                    ];
            }
            """,
            """
            class C
            {
                static int[] items = [1];

                int[] values =
                    [
                        .. items
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SpreadElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_comment_guarded_operand_uses_spread_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int[] items = [1];

                int[] values =
                    [
                        ↓.. // keep

                        items↑
                    ];
            }
            """,
            """
            class C
            {
                static int[] items = [1];

                int[] values =
                    [
                        .. // keep
                            items
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SpreadElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_after_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int[] items = [1];

                int[] values = [↓.. 	items↑];
            }
            """,
            """
            class C
            {
                static int[] items = [1];

                int[] values = [.. items];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SpreadElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_after_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int[] items = [1];

                int[] values = [↓..items↑];
            }
            """,
            """
            class C
            {
                static int[] items = [1];

                int[] values = [.. items];
            }
            """
        );
}

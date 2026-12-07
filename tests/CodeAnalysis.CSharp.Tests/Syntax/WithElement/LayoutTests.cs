#if ROSLYN_5_12_OR_GREATER
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WithElement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(WithElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_attached_and_empty_argument_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> attached = [with(capacity: 10), 1];
                List<int> empty = [with(), 1];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WithElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_opener_break_joins_without_expanding_collection() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> compact =
                    [↓with
                        (capacity: 10)↑, 1];

                List<int> chopped =
                    [
                        ↓with

                        (capacity: 10)↑,
                        1
                    ];
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<int> compact =
                    [with(capacity: 10), 1];

                List<int> chopped =
                    [
                        with(capacity: 10),
                        1
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WithElementSyntax),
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
    public Task Fix_guarded_opener_uses_with_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    [
                        ↓with // guard

                        (capacity: 10)↑,
                        1
                    ];
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    [
                        with // guard
                            (capacity: 10),
                        1
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WithElementSyntax),
            typeof(CollectionExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> items = [↓with 	 (capacity: 10)↑, 1];
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<int> items = [with(capacity: 10), 1];
            }
            """
        );
}
#endif

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IsPatternExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_trailing_and_leading_is_layouts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Person
            {
                public string Name;
                public int Age;
            }

            class C
            {
                bool Inline(object o) => o is null;
                bool Spaced(object o) => o  is  not null;
                bool Property(Person p) => p is { Age: > 18 };
                bool List(int[] values) => values is [1, ..];

                bool Trailing(object o) =>
                    o is
                        not null;

                bool Leading(object o) =>
                    o
                        is not null;

                bool LeadingMultiline(Person p) =>
                    p
                        is {
                            Name: "A",
                            Age: > 18
                        };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_pattern_moves_is_with_pattern_to_next_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Person
            {
                public string Name;
                public int Age;
            }

            class C
            {
                bool M(Person person)
                {
                    return ↓person is {
                        Name: "A",
                        Age: > 18
                    }↑;
                }

                bool Trailing(Person person) =>
                    ↓person is
                        {
                            Name: "A",
                            Age: > 18
                        }↑;
            }
            """,
            """
            class Person
            {
                public string Name;
                public int Age;
            }

            class C
            {
                bool M(Person person)
                {
                    return person
                        is {
                            Name: "A",
                            Age: > 18
                        };
                }

                bool Trailing(Person person) =>
                    person
                        is {
                            Name: "A",
                            Age: > 18
                        };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_pattern_moves_is_with_pattern_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool IsInRange(int value)
                {
                    return ↓value is > 0 and < 10 or > 100 and < 200↑;
                }
            }
            """,
            """
            class C
            {
                bool IsInRange(int value)
                {
                    return value
                        is > 0
                        and < 10
                        or > 100
                        and < 200;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_separated_is_and_pattern_use_one_more_level_leading_is_joins_and_gaps_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool Leading(object o)
                {
                    return ↓o

                    is

                        null↑;
                }

                bool Trailing(object o)
                {
                    return ↓o is

                    not null↑;
                }
            }
            """,
            """
            class C
            {
                bool Leading(object o)
                {
                    return o
                        is null;
                }

                bool Trailing(object o)
                {
                    return o is
                        not null;
                }
            }
            """
        );
}

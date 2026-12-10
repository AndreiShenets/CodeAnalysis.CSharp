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
    public Task No_diagnostic_for_inline_and_leading_is_layouts() =>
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
                bool Spaced(object o) => o is not null;
                bool Property(Person p) => p is { Age: > 18 };
                bool List(int[] values) => values is [1, ..];

                bool InlineMultiline(Person person)
                {
                    return person is
                    {
                        Name: "A",
                        Age: > 18
                    };
                }

                bool GuardedSingleLine(Person person) =>
                    person is // keep
                    { Age: > 18 };

                bool Leading(object o) =>
                    o
                        is not null;

                bool LeadingMultiline(Person p) =>
                    p
                        is
                    {
                        Name: "A",
                        Age: > 18
                    };

                System.Func<object, bool> LambdaDelimited() =>
                    static node
                        => node is not (
                            int
                            or string
                        );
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
    public Task Fix_trailing_is_joins_delimited_multiline_pattern_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Person
            {
                public string Name;
                public int Age;
            }

            class C
            {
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
                bool Trailing(Person person) =>
                    person is
                    {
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
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = false
    )]
    public Task
        Fix_trailing_is_joins_delimited_multiline_pattern_inline_when_dotnet_format_compatibility_is_disabled() =>
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .WithDotnetFormatCompatibility(false)
                .VerifyAsync(
                    """
                    class Person
                    {
                        public string Name;
                        public int Age;
                    }

                    class C
                    {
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
                        bool Trailing(Person person) =>
                            person is {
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
    public Task Fix_separated_leading_is_uses_one_more_level_and_joins_pattern_while_trailing_is_joins_pattern() =>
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
                    return o is not null;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_missing_whitespace_at_is_keyword_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(object value) => ↓(value)is{ }↑;
            }
            """,
            """
            class C
            {
                bool M(object value) => (value) is { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_at_is_keyword_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(object value) => ↓(value)  	 is  { }↑;
            }
            """,
            """
            class C
            {
                bool M(object value) => (value) is { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_narrow_left_part_keeps_delimited_and_continuation_patterns_but_chopped_pattern_moves_is() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string Name = "";

                bool M(C o, int n)
                {
                    bool a =
                        ↓o is { Name: "x",
                            Name.Length: 1 }↑;

                    bool b =
                        o is not // keep
                            null;

                    bool c =
                        ↓n is > 0 and < 10 or > 100 and < 200↑;

                    return a && b && c;
                }
            }
            """,
            """
            class C
            {
                string Name = "";

                bool M(C o, int n)
                {
                    bool a =
                        o is
                        {
                            Name: "x",
                            Name.Length: 1
                        };

                    bool b =
                        o is not // keep
                            null;

                    bool c =
                        n
                            is > 0
                            and < 10
                            or > 100
                            and < 200;

                    return a && b && c;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 25
    )]
    public Task Fix_joinable_designation_break_matches_single_line_layout() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    void M(object o)
                    {
                        bool a ↓= o is int
                                      k↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(object o)
                    {
                        bool a =
                            o is int k;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_inline_delimited_pattern_after_multiline_expression_aligns_with_is_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int Value;

                C Next() => this;

                bool M(C c) =>
                    ↓c
                        .Next()
                        ?.Next() is {
                        Value: > 0
                    }↑;
            }
            """,
            """
            class C
            {
                public int Value;

                C Next() => this;

                bool M(C c) =>
                    c
                        .Next()
                        ?.Next() is
                    {
                        Value: > 0
                    };
            }
            """
        );
}

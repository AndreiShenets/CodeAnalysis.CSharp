using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecursivePattern;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_clauses_designations_and_braces_on_header_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        Point(0, 0) => "positional",
                        Point(1, 1) => "spaced",
                        Point { X: 2 } => "property",
                        Point(3, _) { Y: 3 } point => "both and designated",

                        Point
                        {
                            X: 4,
                            Y: 4
                        }
                            => "braces on type line",

                        Point(
                            5,
                            _
                        )
                        {
                            Y: 5
                        }
                            => "braces after multiline positional clause",

                        { } any => "empty and designated",
                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_whitespace_only_type_break_joins_positional_clause_while_guarded_one_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                string M(Point point) =>
                    point switch
                    {
                        ↓Point
                        (1, 1)↑
                            => "joined",

                        Point // keep
                            (2, 2)
                            => "guarded",

                        _ => "other"
                    };
            }
            """,
            """
            record Point(int X, int Y);

            class C
            {
                string M(Point point) =>
                    point switch
                    {
                        Point(1, 1)
                            => "joined",

                        Point // keep
                            (2, 2)
                            => "guarded",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Property clause join"
    )]
    public Task Fix_whitespace_only_breaks_before_property_clause_join_header_while_guarded_one_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        Point
                        {
                            X: 1,
                            Y: 2
                        }
                            => "multiline after type",

                        ↓Point(3, _)
                        { Y: 3 }↑
                            => "compact after positional clause",

                        Point // keep
                        { X: 4 }
                            => "guarded",

                        _ => "other"
                    };
            }
            """,
            """
            record Point(int X, int Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        Point
                        {
                            X: 1,
                            Y: 2
                        }
                            => "multiline after type",

                        Point(3, _) { Y: 3 }
                            => "compact after positional clause",

                        Point // keep
                        { X: 4 }
                            => "guarded",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Property clause join",
        DotnetFormatCompatibility = false
    )]
    public Task
        Fix_whitespace_only_breaks_before_property_clause_join_header_when_dotnet_format_compatibility_is_disabled() =>
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .WithDotnetFormatCompatibility(false)
                .VerifyAsync(
                    """
                    record Point(int X, int Y);

                    class C
                    {
                        string M(object o) =>
                            o switch
                            {
                                ↓Point
                                {
                                    X: 1,
                                    Y: 2
                                }↑
                                    => "multiline after type",

                                Point // keep
                                    { X: 4 }
                                    => "guarded",

                                _ => "other"
                            };
                    }
                    """,
                    """
                    record Point(int X, int Y);

                    class C
                    {
                        string M(object o) =>
                            o switch
                            {
                                Point {
                                    X: 1,
                                    Y: 2
                                }
                                    => "multiline after type",

                                Point // keep
                                    { X: 4 }
                                    => "guarded",

                                _ => "other"
                            };
                    }
                    """
                );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_property_clause_opens_on_type_line_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(long X, long Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        ↓Point { X: 1000000000000000000, Y: -2000000000000000000 } => "a"↑,

                        _ => "b"
                    };
            }
            """,
            """
            record Point(long X, long Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        Point
                        {
                            X: 1000000000000000000,
                            Y: -2000000000000000000
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Separated designation"
    )]
    public Task Fix_separated_designation_uses_pattern_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        ↓Point(1, 2)

                        point↑
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            record Point(int X, int Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        Point(1, 2)
                            point
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_between_type_clauses_and_designation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record P(int A, P Inner);

            class C
            {
                bool M(object o) => o is ↓P 	(1, _)  { Inner: null }  value↑;

                bool N(object o) => o is ↓P 	{ A: 1 }↑;

                bool K(object o) => o is ↓P(1, _)  value↑;
            }
            """,
            """
            record P(int A, P Inner);

            class C
            {
                bool M(object o) => o is P(1, _) { Inner: null } value;

                bool N(object o) => o is P { A: 1 };

                bool K(object o) => o is P(1, _) value;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_missing_whitespace_between_type_clauses_and_designation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record P(int A, P Inner);

            class C
            {
                bool M(object o) => o is ↓P(1, _){ Inner: null }value↑;

                bool N(object o) => o is ↓P{ A: 1 }↑;

                bool K(object o) => o is ↓P(1, _)value↑;
            }
            """,
            """
            record P(int A, P Inner);

            class C
            {
                bool M(object o) => o is P(1, _) { Inner: null } value;

                bool N(object o) => o is P { A: 1 };

                bool K(object o) => o is P(1, _) value;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(ArgumentListSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_type_break_keeps_host_arguments_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object o = new();

                void Use(bool x) { }

                class Box<T>
                {
                    public int X;
                }

                void M()
                {
                    Use(o is ↓Box
                        <int>↑ { X: 1 });
                }
            }
            """,
            """
            class C
            {
                object o = new();

                void Use(bool x) { }

                class Box<T>
                {
                    public int X;
                }

                void M()
                {
                    Use(o is Box<int> { X: 1 });
                }
            }
            """
        );
}

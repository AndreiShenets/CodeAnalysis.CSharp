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
    public Task No_diagnostic_for_inline_clauses_designations_and_braces_below_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        Point(0, 0) => "positional",
                        Point (1, 1) => "spaced",
                        Point { X: 2 } => "property",
                        Point(3, _) { Y: 3 } point => "both and designated",

                        Point
                        {
                            X: 4,
                            Y: 4
                        }
                            => "braces below type",

                        Point(
                            5,
                            _
                        )
                        {
                            Y: 5
                        }
                            => "braces below multiline positional clause",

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
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_property_clause_moves_brace_below_type_at_pattern_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        ↓Point {
                            X: 1,
                            Y: 2
                        }↑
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
                        Point
                        {
                            X: 1,
                            Y: 2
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
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_property_clause_moves_brace_below_type_in_one_fix() =>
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
}

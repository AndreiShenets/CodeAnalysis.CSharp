using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhenClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(WhenClauseSyntax),
            typeof(CasePatternSwitchLabelSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_separated_conditions_at_clause_level_plus_one() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case int a when a > 99:
                            break;

                        case int b
                        when
                            b > 9
                        :
                            break;

                        case int c
                        when
                            c > -9
                            || c < -99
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
            typeof(WhenClauseSyntax),
            typeof(CasePatternSwitchLabelSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_condition_starts_below_when_at_clause_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case > 0
                        ↓when value > 9
                            || value < 15↑
                        :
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
                        case > 0
                        when
                            value > 9
                            || value < 15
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
            typeof(WhenClauseSyntax),
            typeof(CasePatternSwitchLabelSyntax),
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
    public Task Fix_separated_or_guarded_condition_uses_clause_level_plus_one_removing_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case int x
                        ↓when

                                    x > 9↑
                        :
                            break;

                        case int y
                        ↓when // guard
                        y > 9↑
                        :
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
                        case int x
                        when
                            x > 9
                        :
                            break;

                        case int y
                        when // guard
                            y > 9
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
            typeof(WhenClauseSyntax),
            typeof(CasePatternSwitchLabelSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_predicted_multiline_condition_starts_below_when_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static bool Run(System.Func<bool> f) => f();

                void M(int value)
                {
                    switch (value)
                    {
                        case int x
                        ↓when Run(() => { return x > 0; })↑
                        :
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                static bool Run(System.Func<bool> f) => f();

                void M(int value)
                {
                    switch (value)
                    {
                        case int x
                        when
                            Run(
                                () =>
                                {
                                    return x > 0;
                                }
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
            typeof(WhenClauseSyntax),
            typeof(CasePatternSwitchLabelSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_before_parenthesized_condition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object value)
                {
                    switch (value)
                    {
                        case int a ↓when(a > 0)↑:
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(object value)
                {
                    switch (value)
                    {
                        case int a when (a > 0):
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhenClauseSyntax),
            typeof(CasePatternSwitchLabelSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_condition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object value)
                {
                    switch (value)
                    {
                        case int a ↓when	 (a > 0)↑:
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(object value)
                {
                    switch (value)
                    {
                        case int a when (a > 0):
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhenClauseSyntax),
            typeof(CasePatternSwitchLabelSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_condition_break_keeps_label_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int x;

                bool done;

                void M()
                {
                    switch (x)
                    {
                        case int n when ↓!
                            done↑:
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                int x;

                bool done;

                void M()
                {
                    switch (x)
                    {
                        case int n when !done:
                            break;
                    }
                }
            }
            """
        );
}

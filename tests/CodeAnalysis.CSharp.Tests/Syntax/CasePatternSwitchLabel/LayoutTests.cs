using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CasePatternSwitchLabel;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_and_separated_parts_at_label_baselines() =>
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
                        when b > 9:
                            break;

                        case
                            > 0
                            and < 9
                        when value > 5:
                            break;

                        case
                            < 0
                            or > 100
                        when
                            value > -9
                            || value < -99
                        :
                            break;

                        case
                            int c
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_multiline_pattern_starts_below_keyword_and_colon_uses_label_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(string value)
                {
                    switch (value)
                    {
                        ↓case {
                            Length: > 0,
                            Length: < 9
                        }:↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(string value)
                {
                    switch (value)
                    {
                        case
                        {
                            Length: > 0,
                            Length: < 9
                        }
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_pattern_starts_below_keyword_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Person
            {
                public string Name;
                public long Age;
            }

            class C
            {
                void Property(object o)
                {
                    switch (o)
                    {
                        ↓case Person { Name: "Alexander the Great", Age: 1000000000000000000 }:↑
                            break;
                    }
                }

                void Designation((int, int, int) values)
                {
                    switch (values)
                    {
                        ↓case var (firstDesignatedValue, secondDesignatedValue, thirdValueName):↑
                            break;
                    }
                }
            }
            """,
            """
            class Person
            {
                public string Name;
                public long Age;
            }

            class C
            {
                void Property(object o)
                {
                    switch (o)
                    {
                        case
                            Person
                        {
                            Name: "Alexander the Great",
                            Age: 1000000000000000000
                        }
                        :
                            break;
                    }
                }

                void Designation((int, int, int) values)
                {
                    switch (values)
                    {
                        case
                            var (
                                firstDesignatedValue,
                                secondDesignatedValue,
                                thirdValueName
                            )
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Separated or multiline pattern followed by when clause"
    )]
    public Task Fix_separated_or_multiline_pattern_moves_when_clause_to_label_baseline_keeping_colon_after_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case > 0
                            and < 99 when value > 9:↑
                            break;

                        ↓case
                            int x when x < 0:↑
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
                        case
                            > 0
                            and < 99
                        when value > 9:
                            break;

                        case
                            int x
                        when x < 0:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_separated_when_clause_uses_label_baseline_and_colon_joins_back_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case int x

                                when x > 0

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
                        case int x
                        when x > 0:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "Multiline when clause"
    )]
    public Task Fix_multiline_when_clause_starts_at_label_baseline_and_puts_colon_on_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case int x when
                            x > 9
                            || x < 0:↑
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
                            || x < 0
                        :
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_missing_whitespace_between_case_pattern_filter_and_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case(> 0)when value < 10:↑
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
                        case (> 0) when value < 10:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_between_case_pattern_filter_and_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        ↓case	 > 0  when value < 10 :↑
                            break;

                        ↓case  > 20 :↑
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
                        case > 0 when value < 10:
                            break;

                        case > 20:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_pattern_break_keeps_label_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object o = new();

                class Box<T> { }

                void M()
                {
                    switch (o)
                    {
                        case ↓Box
                            <int>↑ b:
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                object o = new();

                class Box<T> { }

                void M()
                {
                    switch (o)
                    {
                        case Box<int> b:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above
    )]
    public Task Fix_joinable_name_colon_break_places_property_pattern_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class P
                {
                    public string Name = "";

                    public long Age;
                }

                class C
                {
                    int M(object o)
                    {
                        switch (o)
                        {
                            ↓case P { Name: "Alexander the Great", Age
                                : 1000000000000000000 }:↑
                                return 1;
                        }

                        return 0;
                    }
                }
                """,
                """
                class P
                {
                    public string Name = "";

                    public long Age;
                }

                class C
                {
                    int M(object o)
                    {
                        switch (o)
                        {
                            case
                                P
                            {
                                Name: "Alexander the Great",
                                Age: 1000000000000000000
                            }
                            :
                                return 1;
                        }

                        return 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = false
    )]
    public Task Fix_multiline_property_pattern_indents_under_case_when_dotnet_format_compatibility_is_disabled() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(false)
            .VerifyAsync(
                """
                class C
                {
                    void M(string value)
                    {
                        switch (value)
                        {
                            ↓case {
                                Length: > 0,
                                Length: < 9
                            }:↑
                                break;
                        }
                    }
                }
                """,
                """
                class C
                {
                    void M(string value)
                    {
                        switch (value)
                        {
                            case
                                {
                                    Length: > 0,
                                    Length: < 9
                                }
                            :
                                break;
                        }
                    }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

public sealed class DotnetFormatCompatibilityTests
{
    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_interpolation_joins_brace_and_alignment_breaks_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class C
                {
                    string M(int first, int second) =>
                        $"Value ↓{
                            first
                            + second
                        }↑";

                    string WithAlignment(int value) =>
                        $"Value ↓{
                            value
                            , 10
                        }↑";
                }
                """,
                """
                class C
                {
                    string M(int first, int second) =>
                        $"Value {first
                            + second}";

                    string WithAlignment(int value) =>
                        $"Value {value,10}";
                }
                """
            );

    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        DotnetFormatCompatibility = true
    )]
    public Task No_diagnostic_for_joined_multiline_interpolation_in_compat_mode() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class C
                {
                    string M(int first, int second) =>
                        $"Value {first
                            + second,10:N2}";
                }
                """
            );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_with_expression_aligns_braces_to_expression_baseline_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                record R(int A, int B);

                class C
                {
                    R Create(int x) => new(x, x);

                    R M() =>
                        ↓Create(
                            1
                        )
                            with
                            {
                                A = 2,
                                B = 3
                            }↑;
                }
                """,
                """
                record R(int A, int B);

                class C
                {
                    R Create(int x) => new(x, x);

                    R M() =>
                        Create(
                            1
                        )
                            with
                        {
                            A = 2,
                            B = 3
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task No_diagnostic_for_with_expression_braces_at_expression_baseline_in_compat_mode() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                record R(int A, int B);

                class C
                {
                    R Create(int x) => new(x, x);

                    R M(R seed) =>
                        seed
                            with
                        {
                            A = 1,
                            B = 2
                        };

                    R AfterMultiline() =>
                        Create(
                            1
                        )
                            with
                        {
                            A = 2,
                            B = 3
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_switch_expression_aligns_braces_to_expression_baseline_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class C
                {
                    int Compute(int x) => x;

                    int M(int x) =>
                        ↓Compute(
                            x
                        )
                            switch
                            {
                                1 => 10,
                                _ => 0
                            }↑;
                }
                """,
                """
                class C
                {
                    int Compute(int x) => x;

                    int M(int x) =>
                        Compute(
                            x
                        )
                            switch
                        {
                            1 => 10,
                            _ => 0
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task No_diagnostic_for_switch_expression_braces_at_expression_baseline_in_compat_mode() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class C
                {
                    int Compute(int x) => x;

                    int M(int x) =>
                        x
                            switch
                        {
                            1 => 10,
                            _ => 0
                        };

                    int AfterMultiline(int x) =>
                        Compute(
                            x
                        )
                            switch
                        {
                            1 => 10,
                            _ => 0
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
        DotnetFormatCompatibility = true
    )]
    public Task Fix_is_pattern_breaks_before_multiline_bare_property_brace_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Person
                {
                    public string Name = "";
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
                }
                """,
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
                    bool M(Person person)
                    {
                        return person is
                        {
                            Name: "A",
                            Age: > 18
                        };
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        DotnetFormatCompatibility = true
    )]
    public Task No_diagnostic_for_is_pattern_multiline_and_guarded_bare_property_in_compat_mode() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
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
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 60,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_is_pattern_overwidth_single_line_bare_property_expands_without_oscillation_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(60)
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Person
                {
                    public string FirstName = "";
                    public int Age;
                }

                class C
                {
                    bool M(Person person)
                    {
                        return ↓person is { FirstName: "Alexander", Age: > 18 }↑;
                    }
                }
                """,
                """
                class Person
                {
                    public string FirstName = "";
                    public int Age;
                }

                class C
                {
                    bool M(Person person)
                    {
                        return person is
                        {
                            FirstName: "Alexander",
                            Age: > 18
                        };
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(RecursivePatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_recursive_pattern_breaks_before_multiline_typed_property_brace_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
                    bool M(object value) =>
                        value is ↓Person {
                            Name: "A",
                            Age: > 18
                        }↑;

                    int SwitchArm(object value) =>
                        value switch
                        {
                            ↓Person {
                                Name: "A",
                                Age: > 18
                            } => 1↑,

                            _ => 0
                        };
                }
                """,
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
                    bool M(object value) =>
                        value is Person
                        {
                            Name: "A",
                            Age: > 18
                        };

                    int SwitchArm(object value) =>
                        value switch
                        {
                            Person
                            {
                                Name: "A",
                                Age: > 18
                            }
                                => 1,

                            _ => 0
                        };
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
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_case_pattern_breaks_before_multiline_property_brace_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
                    int M(Person person)
                    {
                        switch (person)
                        {
                            ↓case {
                                Name: "A",
                                Age: > 18
                            }:↑
                                return 1;

                            ↓case Person {
                                Name: "B",
                                Age: > 18
                            }:↑
                                return 2;

                            default:
                                return 0;
                        }
                    }
                }
                """,
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
                    int M(Person person)
                    {
                        switch (person)
                        {
                            case
                            {
                                Name: "A",
                                Age: > 18
                            }
                            :
                                return 1;

                            case
                                Person
                            {
                                Name: "B",
                                Age: > 18
                            }
                            :
                                return 2;

                            default:
                                return 0;
                        }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(UnaryPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_unary_pattern_breaks_before_multiline_bare_property_brace_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
                    bool M(Person person) =>
                        person is ↓not {
                            Name: "A",
                            Age: > 18
                        }↑;
                }
                """,
                """
                class Person
                {
                    public string Name = "";
                    public int Age;
                }

                class C
                {
                    bool M(Person person) =>
                        person is not
                        {
                            Name: "A",
                            Age: > 18
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SubpatternSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_subpattern_breaks_before_multiline_bare_property_brace_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Address
                {
                    public string City = "";
                    public string Zip = "";
                }

                class Person
                {
                    public Address Address = new();
                }

                class C
                {
                    bool M(Person person) =>
                        person is
                        {
                            ↓Address: {
                                City: "A",
                                Zip: "1"
                            }↑
                        };
                }
                """,
                """
                class Address
                {
                    public string City = "";
                    public string Zip = "";
                }

                class Person
                {
                    public Address Address = new();
                }

                class C
                {
                    bool M(Person person) =>
                        person is
                        {
                            Address:
                            {
                                City: "A",
                                Zip: "1"
                            }
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_parenthesized_pattern_aligns_bare_multiline_property_brace_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Target
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    bool M(Target t) =>
                        t is ↓(
                            {
                                A: 1,
                                B: 2
                            }
                        )↑;
                }
                """,
                """
                class Target
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    bool M(Target t) =>
                        t is (
                        {
                            A: 1,
                            B: 2
                        }
                        );
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task Fix_binary_pattern_bare_multiline_property_operands_align_to_enclosing_host_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Target
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    bool M(Target t) =>
                        ↓t is {
                            A: 1,
                            B: 2
                        } or {
                            A: 3,
                            B: 4
                        }↑;
                }
                """,
                """
                class Target
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    bool M(Target t) =>
                        t
                            is
                    {
                        A: 1,
                        B: 2
                    }
                            or
                    {
                        A: 3,
                        B: 4
                    };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = true
    )]
    public Task No_diagnostic_for_binary_pattern_bare_and_mixed_multiline_property_operands_in_compat_mode() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithDotnetFormatCompatibility(true)
            .VerifyAsync(
                """
                class Target
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    bool M(Target t) =>
                        t
                            is
                    {
                        A: 1,
                        B: 2
                    }
                            or
                    {
                        A: 3,
                        B: 4
                    };

                    bool Mixed(Target c) =>
                        c
                            is Target
                            {
                                A: 1,
                                B: 2
                            }
                            or
                            {
                                A: 3,
                                B: 4
                            };

                    bool InList(Target[] items) =>
                        items is [
                            {
                                A: 1,
                                B: 2
                            }
                            or
                            {
                                A: 3,
                                B: 4
                            }
                        ];
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IsPatternExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_fifty_character_pattern() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                bool M(string text)
                {
                    return text is "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_fifty_one_character_pattern_moves_is_with_pattern_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(string text)
                {
                    return ↓text is "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"↑;
                }
            }
            """,
            """
            class C
            {
                bool M(string text)
                {
                    return text
                        is "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
                }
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
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 35,
        Items = ItemCount.Single
    )]
    public Task Fix_overlong_line_moves_is_with_fitting_pattern_intact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    bool M(string personName)
                    {
                        return ↓personName is "Alice"↑;
                    }
                }
                """,
                """
                class C
                {
                    bool M(string personName)
                    {
                        return personName
                            is "Alice";
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Single
    )]
    public Task Fix_overlong_delimited_pattern_keeps_is_when_opener_fits_and_moves_is_when_opener_exceeds_max_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class Person
                {
                    public string Name;
                }

                class VeryLongPersonTypeName
                {
                    public string Name;
                }

                class C
                {
                    bool FitsOpener(Person person)
                    {
                        return ↓person is { Name: "Alice" }↑;
                    }

                    bool OverlongOpener(object person)
                    {
                        return ↓person is VeryLongPersonTypeName {
                            Name: "Alice"
                        }↑;
                    }
                }
                """,
                """
                class Person
                {
                    public string Name;
                }

                class VeryLongPersonTypeName
                {
                    public string Name;
                }

                class C
                {
                    bool FitsOpener(Person person)
                    {
                        return person is
                        {
                            Name: "Alice"
                        };
                    }

                    bool OverlongOpener(object person)
                    {
                        return person
                            is VeryLongPersonTypeName
                        {
                            Name: "Alice"
                        };
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_overlong_line_after_narrow_left_part() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    bool M(string s) =>
                        s is "abcdefghijklmnopqrstu";
                }
                """
            );
}

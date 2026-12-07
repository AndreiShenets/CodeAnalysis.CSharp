using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 47
        )
    ]
    public Task No_diagnostic_for_header_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(47)
            .VerifyAsync(
                """
                class C
                {
                    void M(int n)
                    {
                        for (int index = 0; index < n; index++)
                            continue;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 46
        )
    ]
    public Task Fix_header_one_above_limit_expands_one_section_per_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                class C
                {
                    void M(int n)
                    {
                        ↓for (int index = 0; index < n; index++)
                            continue;↑
                    }
                }
                """,
                """
                class C
                {
                    void M(int n)
                    {
                        for (
                            int index = 0;
                            index < n;
                            index++
                        )
                            continue;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 24
        )
    ]
    public Task No_diagnostic_for_unavoidable_section_width_in_expanded_header() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    int index;
                    bool abcdefghijklm;

                    void M()
                    {
                        for (
                            index = 0;
                            abcdefghijklm;
                            index++
                        )
                            continue;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_list_header_at_fifty_characters_or_single_entry_header_above_fifty() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int first, int last, int n, int[] items)
                {
                    for (first = 0, last = n; first < last; first++, last--)
                        continue;

                    for (int index = 0; index < items.Length - 1; index += 2)
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_list_header_at_fifty_one_characters_expands_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int first, int last, int n)
                {
                    ↓for (first = 0, last = n; first <= last; first++, last--)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int first, int last, int n)
                {
                    for (
                        first = 0,
                            last = n;
                        first <= last;
                        first++,
                            last--
                    )
                        continue;
                }
            }
            """
        );
}

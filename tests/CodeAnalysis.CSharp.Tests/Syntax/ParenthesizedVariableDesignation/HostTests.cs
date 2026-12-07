using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedVariableDesignation;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(ForEachVariableStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_designation_in_expanded_foreach_header_uses_var_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (
                        var ↓(key,
                            value)↑
                        in pairs
                    )
                        continue;
                }
            }
            """,
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (
                        var (
                            key,
                            value
                        )
                        in pairs
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(VarPatternSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_var_pattern_designation_uses_pattern_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, int) pair)
                {
                    if (
                        pair
                            is var ↓(x,
                                y)↑
                    )
                        return;
                }
            }
            """,
            """
            class C
            {
                void M((int, int) pair)
                {
                    if (
                        pair
                            is var (
                                x,
                                y
                            )
                    )
                        return;
                }
            }
            """
        );
}

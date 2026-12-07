using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
            typeof(ForEachVariableStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_declared_element_chops_deconstruction_tuple_in_expanded_foreach_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((System.Collections.Generic.List<int>, int)[] rows)
                {
                    ↓foreach ((System.Collections.Generic.List<
                            int
                        > list, _) in rows)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M((System.Collections.Generic.List<int>, int)[] rows)
                {
                    foreach (
                        (
                            System.Collections.Generic.List<
                                int
                            > list,
                            _
                        )
                        in rows
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
            typeof(AssignmentExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_deconstruction_target_chops_declarations_and_operator_moves_below() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, int) pair)
                {
                    ↓(var first,
                        var second) = pair↑;
                }
            }
            """,
            """
            class C
            {
                void M((int, int) pair)
                {
                    (
                        var first,
                        var second
                    )
                        = pair;
                }
            }
            """
        );
}

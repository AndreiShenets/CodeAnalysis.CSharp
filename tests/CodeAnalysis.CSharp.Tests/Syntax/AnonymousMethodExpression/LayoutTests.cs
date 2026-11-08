using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousMethodExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AnonymousMethodExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_parameterless_and_block_anonymous_methods() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Action empty = delegate { };
                    System.Action<int> compact = static delegate(int x) { };

                    System.Func<int, int> block =
                        delegate (int x)
                        {
                            return x;
                        };

                    System.Action parameterless =
                        delegate
                        {
                            M();
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(AnonymousMethodExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_block_body_starts_own_line_with_or_without_parameter_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> listed =
                        ↓delegate (int x) {
                            return x;
                        }↑;

                    System.Action parameterless =
                        ↓async delegate {
                            await System.Threading.Tasks.Task.Yield();
                        }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> listed =
                        delegate (int x)
                        {
                            return x;
                        };

                    System.Action parameterless =
                        async delegate
                        {
                            await System.Threading.Tasks.Task.Yield();
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AnonymousMethodExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_header_breaks_use_continuation_join_parameter_list_and_move_compact_body_below() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Action<int> f =
                        ↓static
                    delegate
                                (int x) { }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Action<int> f =
                        static
                            delegate (int x)
                        { };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AnonymousMethodExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "AllOwnedBoundaries"
    )]
    public Task Fix_misplaced_modifier_parameter_list_and_body_boundaries_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> f =
                        ↓static
                    delegate
                (int x) {
                            return x;
                        }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> f =
                        static
                            delegate (int x)
                        {
                            return x;
                        };
                }
            }
            """
        );
}

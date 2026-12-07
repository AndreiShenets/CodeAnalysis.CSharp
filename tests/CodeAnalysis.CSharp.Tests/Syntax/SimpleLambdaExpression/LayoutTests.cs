using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SimpleLambdaExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_compact_modified_block_and_leading_arrow_lambdas() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> compact = x => x;
                    System.Func<int, int> modified = static x => x;
                    System.Action<int> empty = x => { };

                    System.Func<int, int> block =
                        x =>
                        {
                            return x;
                        };

                    System.Func<int, int> leading =
                        x
                            => x;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_misplaced_modifier_parameter_and_body_boundaries_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> f =
                        ↓static
                    x => {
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
                            x =>
                        {
                            return x;
                        };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(SimpleLambdaExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_block_body_starts_own_line_at_lambda_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> f =
                        ↓x => {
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
                        x =>
                        {
                            return x;
                        };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_expression_body_moves_below_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, string> f =
                        ↓x => @"first
            exact second line"↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int, string> f =
                        x =>
                            @"first
            exact second line";
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_modifiers_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Func<int, System.Threading.Tasks.Task<int>> f =
                    ↓static 	async  x  =>  x↑;

                System.Action<int> g = ↓x  => 	{ }↑;
            }
            """,
            """
            class C
            {
                System.Func<int, System.Threading.Tasks.Task<int>> f =
                    static async x => x;

                System.Action<int> g = x => { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_around_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Func<int, int> f = ↓x=>x↑;

                System.Action<int> g = ↓x=>{ }↑;
            }
            """,
            """
            class C
            {
                System.Func<int, int> f = x => x;

                System.Action<int> g = x => { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_switch_after_leading_arrow_places_braces_at_body_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Func<int, int> M() =>
                    x
                        => ↓x switch { 1 => 2, _ => 0 }↑;
            }
            """,
            """
            class C
            {
                System.Func<int, int> M() =>
                    x
                        => x switch
                        {
                            1 => 2,
                            _ => 0
                        };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(CastExpressionSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_body_break_keeps_body_after_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void Use(object x) { }

                void M()
                {
                    Use((System.Func<bool, bool>)(x => ↓!
                        x↑));
                }
            }
            """,
            """
            class C
            {
                void Use(object x) { }

                void M()
                {
                    Use((System.Func<bool, bool>)(x => !x));
                }
            }
            """
        );
}

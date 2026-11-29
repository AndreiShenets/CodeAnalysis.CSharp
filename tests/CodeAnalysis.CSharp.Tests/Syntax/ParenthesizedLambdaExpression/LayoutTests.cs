using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedLambdaExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_attributed_block_and_leading_arrow_lambdas() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            class A : Attribute { }

            class C
            {
                void M()
                {
                    Func<int> compact = () => 0;
                    Func<int, int> attributed = [A] static int (int x) => x;
                    Action empty = () => { };

                    Func<int> block =
                        () =>
                        {
                            return 0;
                        };

                    Func<int, int> leading =
                        (int value)
                            => value;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_motivating_multiline_parameter_list_moves_arrow_body_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int, int> f ↓= (
                        int first,
                        int second
                    ) => first↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int, int, int> f =
                        (
                            int first,
                            int second
                        )
                            => first;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_block_body_starts_own_line_at_lambda_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int> trailing =
                        ↓() => {
                            return 0;
                        }↑;

                    System.Func<int> separated =
                        ↓() =>

                            {
                            return 0;
                        }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int> trailing =
                        () =>
                        {
                            return 0;
                        };

                    System.Func<int> separated =
                        () =>
                        {
                            return 0;
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_misplaced_attribute_header_parameter_list_and_body_boundaries_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> f =
                        ↓[System.Obsolete] static
                    int

                (int x) => {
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
                        [System.Obsolete]
                        static
                            int (int x) =>
                        {
                            return x;
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attribute_sequence_splits_for_multiline_sequence_or_lambda() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int> sequence =
                        ↓[System.Diagnostics.DebuggerStepThrough]
                    [System.Diagnostics.DebuggerNonUserCode] () => 0↑;

                    System.Func<int> body =
                        ↓[System.Obsolete][System.Diagnostics.DebuggerStepThrough] () =>
                        {
                            return 0;
                        }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int> sequence =
                        [System.Diagnostics.DebuggerStepThrough]
                        [System.Diagnostics.DebuggerNonUserCode]
                        () => 0;

                    System.Func<int> body =
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        () =>
                        {
                            return 0;
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_multiline_expression_body_moves_below_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, string> f =
                        ↓(int x) => @"first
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
                        (int x) =>
                            @"first
            exact second line";
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_leading_arrow_joins_expression_and_trailing_arrow_uses_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> leading =
                        ↓(int value)
                            =>
                                value↑;

                    System.Func<int, int> trailing =
                        ↓(int value) =>
                    value↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int, int> leading =
                        (int value)
                            => value;

                    System.Func<int, int> trailing =
                        (int value) =>
                            value;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_multiline_generic_return_type_separates_modifier_and_parameter_list_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<System.Collections.Generic.Dictionary<string, int>> modified =
                        ↓static System.Collections.Generic.Dictionary<
                                string,
                                int
                            > () => null↑;

                    System.Func<System.Collections.Generic.Dictionary<string, int>> plain =
                        ↓System.Collections.Generic.Dictionary<
                            string,
                            int
                        > () => null↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<System.Collections.Generic.Dictionary<string, int>> modified =
                        static
                            System.Collections.Generic.Dictionary<
                                string,
                                int
                            >
                            ()
                                => null;

                    System.Func<System.Collections.Generic.Dictionary<string, int>> plain =
                        System.Collections.Generic.Dictionary<
                            string,
                            int
                        >
                        ()
                            => null;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_missing_whitespace_at_lambda_header_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
            class A : Attribute { }

            class C
            {
                void M()
                {
                    Func<int, int> first = ↓[A][A]static int(int x)=>x↑;
                    Action second = ↓async()=>{ }↑;
                }
            }
            """,
            """
            using System;

            [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
            class A : Attribute { }

            class C
            {
                void M()
                {
                    Func<int, int> first = [A][A] static int (int x) => x;
                    Action second = async () => { };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_at_lambda_header_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
            class A : Attribute { }

            class C
            {
                void M()
                {
                    Func<int, int> first = ↓[A] [A]  static	int  (int x)  =>  x↑;
                    Action second = ↓async  ()  =>  { }↑;
                }
            }
            """,
            """
            using System;

            [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
            class A : Attribute { }

            class C
            {
                void M()
                {
                    Func<int, int> first = [A][A] static int (int x) => x;
                    Action second = async () => { };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_parameter_type_break_keeps_lambda_on_the_value_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int[], int> f ↓= static (int a, int
                            [] b) => a↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int[], int> f = static (int a, int[] b) => a;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Joinable return type break"
    )]
    public Task Fix_joinable_return_type_break_keeps_lambda_on_the_value_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        var f ↓= int
                            [] (int a) => [a]↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        var f = int[] (int a) => [a];
                    }
                }
                """
            );
}

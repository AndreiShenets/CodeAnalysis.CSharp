using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousMethodExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AnonymousMethodExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_parameterless_and_block_anonymous_methods() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Action empty = delegate { };
                    System.Action<int> compact = static delegate (int x) { };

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
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(AnonymousMethodExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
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
    [
        TestArea(
            typeof(AnonymousMethodExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_header_breaks_use_continuation_join_parameter_list_and_place_compact_or_block_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Action<int> compact =
                        ↓static
                    delegate
                                (int x) { }↑;

                    System.Func<int, int> block =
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
                    System.Action<int> compact =
                        static
                            delegate (int x)
                        { };

                    System.Func<int, int> block =
                        static
                            delegate (int x)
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
            typeof(AnonymousMethodExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_between_modifiers_keyword_parameters_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Action<int> listed = ↓delegate(int x){ }↑;
                    System.Action empty = ↓delegate{ }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Action<int> listed = delegate (int x) { };
                    System.Action empty = delegate { };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousMethodExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_between_modifiers_keyword_parameters_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Action<int> listed = ↓static	 async  delegate  (int x)  { }↑;
                    System.Action empty = ↓delegate  { }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Action<int> listed = static async delegate (int x) { };
                    System.Action empty = delegate { };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousMethodExpressionSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_parameter_list_break_keeps_host_arguments_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void Use(System.Action<int> x) { }

                void M()
                {
                    Use(↓delegate
                        (int x) { }↑);
                }
            }
            """,
            """
            class C
            {
                void Use(System.Action<int> x) { }

                void M()
                {
                    Use(delegate (int x) { });
                }
            }
            """
        );
}

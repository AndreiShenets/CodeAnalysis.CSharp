using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParameterList;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "Explicit-interface identifier, not qualifier, supplies the attached-list baseline"
    )]
    public Task Fix_explicit_interface_identifier_supplies_attached_list_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    void M(int value);
                }

                class C : I
                {
                    void I.
                        M↓(
                int value
                )↑
                    { }
                }
                """,
                """
                interface I
                {
                    void M(int value);
                }

                class C : I
                {
                    void I.
                        M(
                            int value
                        )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_continued_semicolon_only_header_supplies_list_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract
                        void M↓(
                        int value
                    )↑;
                }
                """,
                """
                abstract class C
                {
                    public abstract
                        void M(
                            int value
                        );
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_continued_operator_supplies_structural_level_without_correcting_parent_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    public static C operator
                 +↓(
                C first,
                C second
                )↑ => first;
                }
                """,
                """
                class C
                {
                    public static C operator
                 +(
                            C first,
                            C second
                        ) => first;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ConversionOperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_detached_opener_under_unformatted_host_does_not_join_or_reindent_parent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    public static explicit operator int
                 ↓(
                C value
                )↑ => 0;
                }
                """,
                """
                class C
                {
                    public static explicit operator int
                 (
                            C value
                        ) => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(LocalFunctionStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_attached_list_uses_detached_type_parameter_start_not_its_closing_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        void Local
                            <
                                T,
                                U
                            >↓(
                int value
                )↑
                        { }
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local
                            <
                                T,
                                U
                            >(
                                int value
                            )
                        { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_lambda_list_uses_assigned_continuation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int, int> action =
                        ↓(
                int value
                )↑ => value;
                }
                """,
                """
                class C
                {
                    System.Func<int, int> action =
                        (
                            int value
                        ) => value;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(AnonymousMethodExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_anonymous_method_list_preserves_preformatted_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    System.Action<int> action =
                        delegate↓(
                int value
                )↑
                        { };
                }
                """,
                """
                class C
                {
                    System.Action<int> action =
                        delegate(
                            int value
                        )
                        { };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ExtensionBlockDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_extension_receiver_list_uses_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension↓(
                string value)↑
                    {
                        public int Length => value.Length;
                    }
                }
                """,
                """
                static class Extensions
                {
                    extension(
                        string value
                    )
                    {
                        public int Length => value.Length;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_primary_constructor_parameters_use_type_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C↓(int first,
                int second)↑;
                """,
                """
                class C(
                    int first,
                    int second
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_multiline_parent_without_list_trigger_or_for_omitted_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C(int first, int second)
                {
                }

                System.Func<int, int> f = value => value;
                System.Action action = delegate { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Literal | TriviaKind.BlockComment
    )]
    public Task Fix_parameter_starts_preserves_preformatted_attributes_and_delegated_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                delegate void D  ↓(
                [System.Runtime.InteropServices.In]
                    ref
                 int first,
                string second = @"first

                 last"
                      )↑  /* exterior
                 unchanged */
                ;
                """,
                """
                delegate void D  (
                    [System.Runtime.InteropServices.In]
                    ref
                 int first,
                    string second = @"first

                 last"
                )  /* exterior
                 unchanged */
                ;
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_detached_invocation_opener_preserves_host_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine
                    ↓(
                1)↑;
                """,
                """
                System.Console.WriteLine
                    (
                        1
                    );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_attached_creation_list_inherits_continued_type_start_not_closing_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    object value = new
                        System.Tuple<
                            int
                        >↓(
                1)↑;
                }
                """,
                """
                class C
                {
                    object value = new
                        System.Tuple<
                            int
                        >(
                            1
                        );
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_implicit_creation_preserves_detached_opener_and_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int> value = new
                        ↓(
                1)↑ /* exterior */;
                }
                """,
                """
                class C
                {
                    System.Tuple<int> value = new
                        (
                            1
                        ) /* exterior */;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(PrimaryConstructorBaseTypeSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_primary_base_arguments_preserves_preformatted_header_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class B(int first, int second) { }

                class C(int value)
                    : B↓(
                value, value)↑
                { }
                """,
                """
                class B(int first, int second) { }

                class C(int value)
                    : B(
                        value,
                        value
                    )
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_base_and_this_arguments_preserves_prefix_interiors_at_flat_initializer_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class B
                {
                    protected B(ref int first, in int second, out int third) => third = 0;
                }

                class C : B
                {
                    C(ref int value)
                        : base↓(
                first: ref   value, second: in value, third: out int ignored)↑
                    { }

                    C(ref int value, bool unused)
                        : this↓(
                ref   value)↑
                    { }
                }
                """,
                """
                class B
                {
                    protected B(ref int first, in int second, out int third) => third = 0;
                }

                class C : B
                {
                    C(ref int value)
                        : base(
                            first: ref   value,
                            second: in value,
                            third: out int ignored
                        )
                    { }

                    C(ref int value, bool unused)
                        : this(
                            ref   value
                        )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_conditional_delegate_dynamic_and_function_pointer_calls_share_list_rules()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectCompilationOptions(
                    projectId,
                    ((CSharpCompilationOptions)solution.GetProject(projectId)!.CompilationOptions!).WithAllowUnsafe(true)
                )
        );

        return test.VerifyAsync(
            """
            unsafe class C
            {
                void M(string value, System.Action<int, int> action, dynamic dynamicCall, delegate*<int, int, void> pointer)
                {
                    value?.Substring↓(
            startIndex: 0, length: 1)↑;

                    action↓(
            1, 2)↑;

                    dynamicCall↓(
            1, value: 2)↑;

                    pointer↓(
            1, 2)↑;
                }
            }
            """,
            """
            unsafe class C
            {
                void M(string value, System.Action<int, int> action, dynamic dynamicCall, delegate*<int, int, void> pointer)
                {
                    value?.Substring(
                        startIndex: 0,
                        length: 1
                    );

                    action(
                        1,
                        2
                    );

                    dynamicCall(
                        1,
                        value: 2
                    );

                    pointer(
                        1,
                        2
                    );
                }
            }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
#pragma warning disable RSEXPERIMENTAL006 // Roslyn's collection-argument host is part of the all-host contract.
        typeof(WithElementSyntax),
#pragma warning restore RSEXPERIMENTAL006
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_collection_with_arguments_preserves_collection_boundaries()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectParseOptions(
                    projectId,
                    ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!).WithLanguageVersion(LanguageVersion.Preview)
                )
        );

        return test.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.List<int> values = [with↓(
            capacity: 4)↑, 1];
            }
            """,
            """
            class C
            {
                System.Collections.Generic.List<int> values = [with(
                    capacity: 4
                ), 1];
            }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(AttributeArgumentSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_nested_nameof_preserves_distinct_attribute_argument_list_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                [
                    System.Obsolete(

                    nameof↓(
                C)↑

                  )
                ]
                class C { }
                """,
                """
                [
                    System.Obsolete(

                    nameof(
                            C
                        )

                  )
                ]
                class C { }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(BracketedArgumentListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_nested_invocation_preserves_distinct_bracketed_list_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int value = (new int[3])[

                        System.Math.Max↓(
                0, 1)↑

                      ];
                }
                """,
                """
                class C
                {
                    int value = (new int[3])[

                        System.Math.Max(
                            0,
                            1
                        )

                      ];
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_fitting_list_after_multiline_type_and_empty_or_omitted_creation_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                object value = new System.Tuple<
                    int
                >(1);

                object empty = new object(  );
                object omitted = new object { };
            }
            """
        );
}

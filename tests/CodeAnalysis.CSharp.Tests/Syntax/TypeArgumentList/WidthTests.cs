using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeArgumentList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 27,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_list_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int, long>
                        value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 26,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_list_line_one_above_width_limit_chops_after_declaration_steps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple↓<int, long>↑
                        value;
                }
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        long
                    >
                        value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_outer_chop_leaves_fitting_inner_list_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple↓<int, System.Tuple<long, long>>↑
                        value;
                }
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        System.Tuple<long, long>
                    >
                        value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_inner_list_chops_in_its_new_context_when_outer_chop_is_insufficient() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple↓<int, System.Tuple<long, long>>↑
                        value;
                }
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        System.Tuple<
                            long,
                            long
                        >
                    >
                        value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_overlong_compact_omitted_list() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    object value =
                        typeof(System.Collections.Generic.Dictionary<,>);
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 36,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_type_arguments_chop_after_insufficient_value_argument_chop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Tuple.Create↓<int, string>↑↓(1, "a")↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Tuple.Create<
                            int,
                            string
                        >(
                            1,
                            "a"
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 36,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_opener_join_keeps_value_arguments_first_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    static int J<T>(T a, T b) => 0;

                    void M()
                    {
                        ↓J
                            <string>↑↓("first", "second")↑;
                    }
                }
                """,
                """
                class C
                {
                    static int J<T>(T a, T b) => 0;

                    void M()
                    {
                        J<string>(
                            "first",
                            "second"
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(ObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 46,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_creation_value_argument_chop_suffices_and_type_arguments_stay_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        object value =
                            new System.Tuple<int, string>↓(1, "a")↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        object value =
                            new System.Tuple<int, string>(
                                1,
                                "a"
                            );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(ObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_creation_type_arguments_chop_after_insufficient_value_argument_chop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        object value =
                            new System.Tuple↓<int, string>↑↓(1, "a")↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        object value =
                            new System.Tuple<
                                int,
                                string
                            >(
                                1,
                                "a"
                            );
                    }
                }
                """
            );

    // Audit #3: moving the value below `=` makes every line fit; the type arguments stay compact.
    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_value_move_below_equals_keeps_declaration_type_arguments_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            class C
            {
                void M(string text)
                {
                    Dictionary<string, int> lookup ↓= text.Split(',').ToDictionary(part => part, part => part.Length, StringComparer.Ordinal)↑;
                }
            }
            """,
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            class C
            {
                void M(string text)
                {
                    Dictionary<string, int> lookup =
                        text.Split(',')
                            .ToDictionary(part => part, part => part.Length, StringComparer.Ordinal);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 35
        )
    ]
    public Task Fix_arrow_value_move_after_empty_parameter_list_keeps_generic_return_type_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                using System.Threading.Tasks;

                class C
                {
                    async Task<int> M() ↓=> -await Task.FromResult(1)↑;
                }
                """,
                """
                using System.Threading.Tasks;

                class C
                {
                    async Task<int> M() =>
                        -await Task.FromResult(1);
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(ParenthesizedLambdaExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 42
        )
    ]
    public Task Fix_lambda_return_type_arguments_stay_compact_when_the_parameter_list_chop_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    void M()
                    {
                        var f ↓= Dictionary<string, int> (int a, int b) => new()↑;
                    }
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    void M()
                    {
                        var f =
                            Dictionary<string, int> (
                                int a,
                                int b
                            )
                                => new();
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(QualifiedNameSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 42
        )
    ]
    public Task Fix_qualifier_type_arguments_stay_compact_when_the_declaration_split_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                class Outer<T, U>
                {
                    public class Inner { }
                }

                class C
                {
                    void M()
                    {
                        Outer<string, int>.Inner value ↓= new()↑;
                    }
                }
                """,
                """
                class Outer<T, U>
                {
                    public class Inner { }
                }

                class C
                {
                    void M()
                    {
                        Outer<string, int>.Inner value =
                            new();
                    }
                }
                """
            );

    // The joined omitted list adds no width: the joined line ends exactly at the limit.
    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.At,
            MaxLineLength = 41,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joined_omitted_list_ends_exactly_at_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                class C
                {
                    object t = typeof(System.Func↓<
                            ,,,,>↑);
                }
                """,
                """
                class C
                {
                    object t = typeof(System.Func<,,,,>);
                }
                """
            );
}

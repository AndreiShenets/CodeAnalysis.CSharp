using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LocalFunctionStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 34,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attribute_separation_satisfies_width_before_body_movement_or_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓[System.Obsolete] void Local(int value) { }↑

                        ↓[System.Obsolete] int Arrow() => 0;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        void Local(int value) { }

                        [System.Obsolete]
                        int Arrow() => 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 28,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_movement_satisfies_width_without_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static void Local() { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static void Local()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 24,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_compact_body_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        void Local() { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 23,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_moves_compact_body_one_character_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓void Local() { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 24
        )
    ]
    public Task Fix_moves_whole_arrow_clause_one_above_limit_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓int Local() => 0;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int Local()
                            => 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 25,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_unavoidable_expression_width_on_a_separate_body_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        string Local() =>
                            "An indivisible string longer than the configured limit";
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 34,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_long_name_prefix_requires_generic_expansion_after_parameter_chopping_prediction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static void VeryLongLocalName<T, U>(T firstParameter, U secondParameter) { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static void
                            VeryLongLocalName<
                                T,
                                U
                            >(
                                T firstParameter,
                                U secondParameter
                            )
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 32,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_name_width_move_rebases_clause_start_but_not_arrow_or_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static T LongLocalName<T>() where T : class
                            => null
                            ;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static T
                            LongLocalName<T>()
                                where T : class
                            => null
                        ;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PredefinedTypeSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 18,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_name_then_return_type_movement_preserves_compact_empty_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static void LocalWithAVeryLongName() { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static
                            void
                            LocalWithAVeryLongName()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_modifiers_move_right_to_left_after_return_type_and_stop_when_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static async void Run() { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static async
                            void
                            Run()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 19,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_every_modifier_after_the_first_moves_right_to_left_until_lines_fit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(19)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static async void Run() { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static
                            async
                            void
                            Run()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 54,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_section_movement_stops_at_fitting_inline_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(54)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓void Local<T>() where T : class, System.IDisposable, new() { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>()
                            where T : class, System.IDisposable, new()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_bodyless_local_function_moves_return_type_with_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static extern int LocalFunctionWithAVeryLongName();↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static extern
                            int LocalFunctionWithAVeryLongName();
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 36,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_overwidth_local_function_chops_parameters_before_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    void Outer()
                    {
                        ↓void LocalFunc<T>(int first, int second) { }↑
                    }
                }
                """,
                """
                class C
                {
                    void Outer()
                    {
                        void LocalFunc<T>(
                            int first,
                            int second
                        )
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 18
        )
    ]
    public Task Fix_moved_name_and_parameters_place_binary_body_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static int F(int a, int b) => a + b;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static int
                            F(
                                int a,
                                int b
                            )
                                => a
                                    + b;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 22
        )
    ]
    public Task Fix_moved_name_and_parameters_place_binary_body_that_exceeds_after_the_arrow_moves_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static int F23(int a, int b) => a + b;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static int
                            F23(
                                int a,
                                int b
                            )
                                => a
                                    + b;
                    }
                }
                """
            );
}

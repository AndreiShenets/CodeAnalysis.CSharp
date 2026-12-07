using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MethodDeclaration;

public partial class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Trivia = TriviaKind.BlockComment,
            ExplicitUniqueAttribute =
                "Whole-specifier width movement recalculates separated dot, identifier and attached-list baselines"
        )
    ]
    public Task Fix_width_movement_recalculates_separated_dot_identifier_and_attached_list_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                interface I
                {
                    object M(int value);
                }

                class C : I
                {
                    ↓object I /* interface explanation */
                        .
                        M(
                            int value
                        )
                        => null;↑
                }
                """,
                """
                interface I
                {
                    object M(int value);
                }

                class C : I
                {
                    object
                        I /* interface explanation */
                            .
                            M(
                                int value
                            )
                                => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_long_name_prefix_requires_generic_expansion_after_parameter_chopping_prediction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void VeryLongMethodName<T, U>(T firstParameter, U secondParameter) { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        VeryLongMethodName<
                            T,
                            U
                        >(
                            T firstParameter,
                            U secondParameter
                        )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 25
        )
    ]
    public Task Fix_whole_return_type_movement_preserves_qualified_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Collections.IList M() =>
                        null;↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Collections.IList
                        M() =>
                            null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attribute_separation_satisfies_width_before_body_movement_or_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M(int value) { }↑

                    ↓[System.Obsolete] int N() => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M(int value) { }

                    [System.Obsolete]
                    int N() => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_movement_satisfies_width_without_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public void M() { }↑
                }
                """,
                """
                class C
                {
                    public void M()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_name_width_move_rebases_clause_start_but_not_arrow_or_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static T LongMethodName<T>() where T : class
                        => null
                        ;↑
                }
                """,
                """
                class C
                {
                    public static T
                        LongMethodName<T>()
                            where T : class
                        => null
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PredefinedTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_name_then_return_type_movement_preserves_compact_empty_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void MethodWithAVeryLongName() { }↑
                }
                """,
                """
                class C
                {
                    public static
                        void
                        MethodWithAVeryLongName()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_moves_initially_inline_explicit_interface_specifier_and_identifier_together() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                interface I
                {
                    static abstract void
                        LongMethodName();
                }

                class C : I
                {
                    ↓static void I.LongMethodName() { }↑
                }
                """,
                """
                interface I
                {
                    static abstract void
                        LongMethodName();
                }

                class C : I
                {
                    static void
                        I.LongMethodName()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_return_type_as_first_component_does_not_gain_a_blank_first_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                interface I
                {
                    ↓object MethodWithAVeryLongName();↑
                }
                """,
                """
                interface I
                {
                    object
                        MethodWithAVeryLongName();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_name_stays_after_return_type_not_wider_than_one_indent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓void MethodWithAVeryLongName() { }↑
                }
                """,
                """
                class C
                {
                    void MethodWithAVeryLongName()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 16,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_compact_body_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    void M() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 15,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_moves_compact_body_one_character_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { }↑
                }
                """,
                """
                class C
                {
                    void M()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(MethodDeclarationSyntax),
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
                    string M() =>
                        "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 16
        )
    ]
    public Task Fix_moves_whole_arrow_clause_one_above_limit_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓int M() => 0;↑
                }
                """,
                """
                class C
                {
                    int M()
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 24,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_modifiers_move_right_to_left_after_return_type_and_stop_when_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    ↓protected internal static void Run() { }↑
                }
                """,
                """
                class C
                {
                    protected internal
                        static
                        void
                        Run()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 16,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_every_modifier_after_the_first_moves_right_to_left_until_lines_fit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓protected internal static void Run() { }↑
                }
                """,
                """
                class C
                {
                    protected
                        internal
                        static
                        void
                        Run()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Width applies after the empty-interior join"
        )
    ]
    public Task Fix_overlong_line_after_empty_parameter_join_applies_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M<T>(
                    ) where T : class { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M<T>() where T : class { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_parameter_opener_join_causes_overlength_and_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract void Method
                    (int first, int second);↑
                }
                """,
                """
                abstract class C
                {
                    public abstract void Method(
                        int first,
                        int second
                    );
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 50,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_parameter_chop_keeps_generic_return_type_compact_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    public async Task<int> MAsync↓(string first, string second)↑
                    {
                        return 0;
                    }

                    ↓public Task<int>? NAsync(string first, string second) => null;↑

                    ↓public Task<int>[] OAsync(string first, string second) => [];↑

                    ↓public Task<List<int>>? PAsync(string first, string second) => null;↑
                }
                """,
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    public async Task<int> MAsync(
                        string first,
                        string second
                    )
                    {
                        return 0;
                    }

                    public Task<int>? NAsync(
                        string first,
                        string second
                    )
                        => null;

                    public Task<int>[] OAsync(
                        string first,
                        string second
                    )
                        => [];

                    public Task<List<int>>? PAsync(
                        string first,
                        string second
                    )
                        => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_parameter_chop_keeps_tuple_and_function_pointer_return_types_compact_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                using System.Collections.Generic;

                unsafe class C
                {
                    ↓(int A, int B) M(int value, string t) => default;↑

                    ↓(int A, int B)? N(int value, string t) => null;↑

                    ↓delegate*<int, void> O(int value, string t) => null;↑

                    ↓IEnumerable<(int A, int B)>? P(int value, string t) => null;↑
                }
                """,
                """
                using System.Collections.Generic;

                unsafe class C
                {
                    (int A, int B) M(
                        int value,
                        string t
                    )
                        => default;

                    (int A, int B)? N(
                        int value,
                        string t
                    )
                        => null;

                    delegate*<int, void> O(
                        int value,
                        string t
                    )
                        => null;

                    IEnumerable<(int A, int B)>? P(
                        int value,
                        string t
                    )
                        => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_moved_tuple_return_type_places_elements_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓internal (string FirstNodeName, string SecondNodeName, bool Changed) Normalize() => default;↑
            }
            """,
            """
            class C
            {
                internal
                    (
                        string FirstNodeName,
                        string SecondNodeName,
                        bool Changed
                    )
                    Normalize()
                        => default;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 20
        )
    ]
    public Task Fix_moved_name_and_parameters_place_binary_body_that_exceeds_after_the_arrow_moves_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static int F23(int a, int b) => a + b;↑
                }
                """,
                """
                class C
                {
                    public static
                        int
                        F23(
                            int a,
                            int b
                        )
                            => a
                                + b;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 24
        )
    ]
    public Task Fix_joinable_qualified_return_type_break_moves_name_instead_of_chopping_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    ↓System.
                    Func<int> M() =>
                        () => 0;↑
                }
                """,
                """
                class C
                {
                    System.Func<int>
                        M() =>
                            () => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 16,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_parameter_list_chops_overlong_expression_body_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓int M(
                        int a) => a + 1;↑
                }
                """,
                """
                class C
                {
                    int M(
                        int a
                    )
                        => a
                            + 1;
                }
                """
            );
}

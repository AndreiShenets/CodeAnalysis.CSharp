using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterList;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Single
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_single_entry_final_fallback_preserves_unavoidable_prefix_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    void
                        MethodWithAnUnavoidableLongName↓<T>↑()
                    { }
                }
                """,
                """
                class C
                {
                    void
                        MethodWithAnUnavoidableLongName<
                            T
                        >()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_normalizes_multiline_list_before_width_and_reconciles_constraints_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U,
                V>() where T : class => System.Console.WriteLine(0);↑
                }
                """,
                """
                class C
                {
                    void M<
                        T,
                        U,
                        V
                    >()
                        where T : class
                        => System.Console.WriteLine(0);
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 13,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_current_list_line_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(13)
            .VerifyAsync(
                """
                class
                    C<T, U>;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 12,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_current_list_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                class
                    C<T, U>;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 11,
        Items = ItemCount.Multiple
    )]
    public Task Fix_current_list_line_one_above_width_limit_at_final_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(11)
            .VerifyAsync(
                """
                class
                    C↓<T, U>↑;
                """,
                """
                class
                    C<
                        T,
                        U
                    >;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment
    )]
    public Task Fix_full_current_line_suffix_pressure_preserves_parent_owned_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class
                    C↓<T, U>↑ /* suffix */
                { }
                """,
                """
                class
                    C<
                        T,
                        U
                    > /* suffix */
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 16,
        Items = ItemCount.Multiple
    )]
    public Task Fix_preserved_inline_spacing_contributes_to_final_width_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class
                    C↓<T,          U>↑;
                """,
                """
                class
                    C<
                        T,
                        U
                    >;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 12,
        Items = ItemCount.Multiple
    )]
    public Task Fix_owned_indentation_before_width_without_ineffective_extra_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                class C↓<
                            T,
                            U
                    >↑
                { }
                """,
                """
                class C<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 12,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_exhausted_fallback_with_unavoidable_long_entry() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                class C<
                    TUnavoidablyLongParameterName
                >
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 30,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_for_overlong_comment_line_outside_delimiter_span() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T, U> /* short
                This exterior comment line is longer than the configured width.
                */
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_earlier_body_move_removes_suffix_pressure_without_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() { }↑ // This explanation exceeds the configured line length.
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                    { } // This explanation exceeds the configured line length.
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Constraint section is a sufficient earlier width reduction"
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_earlier_constraint_move_stops_before_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T : class where U : class { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Ordinary parameter chopping is a sufficient earlier width reduction"
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_earlier_parameter_chop_stops_before_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>(T firstParameter, U secondParameter) { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>(
                        T firstParameter,
                        U secondParameter
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Name movement is a sufficient earlier width reduction"
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_earlier_name_move_stops_before_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void CreateValue<T, U>() { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        CreateValue<T, U>()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 28,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_earlier_return_type_move_preserves_short_generic_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Int32 M<T, U>() => 0;↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Int32
                        M<T, U>() =>
                        0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_final_generic_fallback_retains_earlier_name_move_and_rebases_following_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void M<TFirstParameterName, TSecondParameterName>(int first, int second) { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        M<
                            TFirstParameterName,
                            TSecondParameterName
                        >(
                            int first,
                            int second
                        )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after MethodDeclaration migration supports TypeParameterList composition without legacy traversal: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_bodyless_final_fallback_preserves_return_and_name_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract System.Int32 M<TFirstParameterName, TSecondParameterName>();↑
                }
                """,
                """
                abstract class C
                {
                    public abstract
                        System.Int32
                        M<
                            TFirstParameterName,
                            TSecondParameterName
                        >();
                }
                """
            );
}

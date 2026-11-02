using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration;

[Skip(
    "Re-enable after MethodDeclaration migration reviews method/clause width cooperation and fixes diagnostic ownership: "
    + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
)]
public class ConstraintClauseWidthTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_clause_normalization_reconciles_attribute_separation_before_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M<T>(int value) where T : class,
                new() { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M<T>(int value)
                        where T
                            : class,
                            new()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_unavoidable_constraint_width_without_unrelated_header_breaks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    void M<T>(int x)
                        where T
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_name_movement_preserves_standalone_semicolon_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract void LongMethodName<T>() where T : class,
                new()

                        ;↑
                }
                """,
                """
                abstract class C
                {
                    public abstract void
                        LongMethodName<T>()
                            where T
                                : class,
                                new()
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_continues_left_when_both_clause_lines_remain_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>(T first, U second) where T : class, System.IDisposable, new() where U : class, System.IDisposable, new() { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>(T first, U second)
                        where T
                            : class,
                            System.IDisposable,
                            new()
                        where U
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 50,
        Items = ItemCount.Multiple
    )]
    public Task Fix_section_movement_stops_at_fitting_inline_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T>() where T : class, System.IDisposable, new() { }↑
                }
                """,
                """
                class C
                {
                    void M<T>()
                        where T : class, System.IDisposable, new()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 35,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_body_movement_stops_before_section_and_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T>() where T : class { }↑ // This body suffix remains unavoidably overlong.
                }
                """,
                """
                class C
                {
                    void M<T>() where T : class
                    { } // This body suffix remains unavoidably overlong.
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36,
        Items = ItemCount.Single
    )]
    public Task Fix_rechecks_inline_clause_width_after_name_changes_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void LongMethodName<T>() where T : System.IDisposable { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        LongMethodName<T>()
                            where T
                                : System.IDisposable
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    public Task Fix_name_movement_recalculates_clause_but_not_arrow_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static T LongMethodName<T>() where T : class,
                new() => new T();↑
                }
                """,
                """
                class C
                {
                    public static T
                        LongMethodName<T>()
                            where T
                                : class,
                                new()
                        => new T();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 45,
        Items = ItemCount.Multiple
    )]
    public Task Fix_expands_rightmost_clause_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>(T first, U second) where T : class where U : class, System.IDisposable, new() { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>(T first, U second)
                        where T : class
                        where U
                            : class,
                            System.IDisposable,
                            new()
                    { }
                }
                """
            );
}

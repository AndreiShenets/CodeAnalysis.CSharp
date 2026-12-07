using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExtensionBlockDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 46
        )
    ]
    public Task No_diagnostic_one_column_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 45
        )
    ]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 44
        )
    ]
    public Task Fix_body_width_stops_before_constraint_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value) where T : class { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_section_one_column_above_limit_after_body_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value) where T : class { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_section_indentation_before_width_preserves_fitting_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value)
                                where T : class, new()
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class, new()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 60,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_only_overlong_clause_expands_before_receiver() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T, U>((T, U) value) where T : class, new() where U : class, System.Collections.Generic.IEnumerable<T>, new() { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T : class, new()
                        where U
                            : class,
                                System.Collections.Generic.IEnumerable<T>,
                                new()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 44,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_receiver_stops_width_before_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>((T First, T Second, T Third) value) where T : class { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(
                        (T First, T Second, T Third) value
                    )
                        where T : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 42,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_type_parameters_are_last_after_receiver_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<TFirstElement, TSecondElement>((TFirstElement, TSecondElement) v) { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<
                        TFirstElement,
                        TSecondElement
                    >(
                        (TFirstElement, TSecondElement) v
                    )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_width_outside_extension_header() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                static class E
                {
                    extension(string value)
                    {
                        // An unbreakable body comment must not expand the extension header.
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Receiver opener join precedes width"
        )
    ]
    public Task Fix_overlong_line_after_receiver_opener_join_chops_receiver() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension
                        (int receiverValueWithLongName)
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension(
                        int receiverValueWithLongName
                    )
                    { }
                }
                """
            );
}

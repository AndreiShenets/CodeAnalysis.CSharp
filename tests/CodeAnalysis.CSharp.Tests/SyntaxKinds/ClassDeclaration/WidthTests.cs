using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ClassDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    public Task Fix_base_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class B(int value);

                interface IMarker { }

                ↓class C<T>(int value) : B(value), IMarker where T : class;↑
                """,
                """
                class B(int value);

                interface IMarker { }

                class C<T>(int value)
                    : B(value), IMarker
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attribute_exterior_width_before_class_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] class C<T> where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                class C<T> where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 28
    )]
    public Task No_diagnostic_one_column_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 27
    )]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 26
    )]
    public Task Fix_section_one_column_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                ↓class C<T> where T : class;↑
                """,
                """
                class C<T>
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 27,
        Items = ItemCount.Multiple
    )]
    public Task Fix_whole_section_width_preserves_fitting_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class, new() where U : class, new();↑
                """,
                """
                class C<T, U>
                    where T : class, new()
                    where U : class, new();
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_section_ignores_overlong_namespace_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                namespace ExceptionallyLongNamespaceWhoseNameExceedsTheLimit
                {
                    ↓class C<T>
                where T : class;↑
                }
                """,
                """
                namespace ExceptionallyLongNamespaceWhoseNameExceedsTheLimit
                {
                    class C<T>
                        where T : class;
                }
                """
            );
}

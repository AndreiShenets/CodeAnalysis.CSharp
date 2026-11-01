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
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 29
    )]
    public Task Fix_body_width_stops_before_constraint_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓class C<T> where T : class { }↑
                """,
                """
                class C<T> where T : class
                { }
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
        MaxLineLength = 30
    )]
    public Task No_diagnostic_for_compact_body_at_exact_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T> where T : class { }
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
        MaxLineLength = 28
    )]
    public Task Fix_identifier_width_preserves_generics_and_rebases_constraints_not_bases() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                interface IMarker { }

                ↓public partial class LongName<T> : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                public partial class
                    LongName<T>
                    : IMarker
                        where T : class;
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
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after TypeParameterList migration supports this class-width interaction: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265"
    )]
    public Task Fix_type_parameters_are_last_after_identifier_movement_and_empty_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓public partial class C<TFirstParameter, TSecondParameter>();↑
                """,
                """
                public partial class
                    C<
                        TFirstParameter,
                        TSecondParameter
                    >();
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after ParameterList migration supports this class-width interaction: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264"
    )]
    public Task Fix_primary_parameters_stop_width_before_identifier_and_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓public partial class C<T>(int first, int second);↑
                """,
                """
                public partial class C<T>(
                    int first,
                    int second
                );
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36,
        Items = ItemCount.Multiple
    )]
    public Task Fix_two_base_entries_stop_width_before_arguments_and_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class B(int first, int second);

                interface IFirstLongMarker { }

                ↓class C<T>(int first, int second) : B(first, second), IFirstLongMarker;↑
                """,
                """
                class B(int first, int second);

                interface IFirstLongMarker { }

                class C<T>(int first, int second)
                    : B(first, second),
                    IFirstLongMarker;
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(PrimaryConstructorBaseTypeSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 35,
        Items = ItemCount.Multiple
    )]
    public Task Fix_primary_base_arguments_stop_width_before_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class B(int first, int second);

                ↓class C<T>(int first, int second) : B(first + second, first + second);↑
                """,
                """
                class B(int first, int second);

                class C<T>(int first, int second)
                    : B(
                        first + second,
                        first + second
                    );
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 28,
        Items = ItemCount.Multiple
    )]
    public Task Fix_required_base_count_chopping_survives_width_stopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                ↓class C<T>(int value) : IOne, ITwo, IThree;↑
                """,
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                class C<T>(int value)
                    : IOne,
                    ITwo,
                    IThree;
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
        MaxLineLength = 45,
        Items = ItemCount.Multiple
    )]
    public Task Fix_only_overlong_clause_expands_after_body_and_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓class C<T, U>(int value) where T : class, new() where U : class, System.IDisposable, new() { }↑
                """,
                """
                class C<T, U>(int value)
                    where T : class, new()
                    where U
                        : class,
                        System.IDisposable,
                        new()
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 24
    )]
    public Task No_diagnostic_for_exhausted_identifier_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                public partial class
                    ExceptionallyLongUnbreakableClassName;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 30,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_overlong_body_and_detached_comments() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T>
                {
                    // An unbreakable body comment must not expand the class header.
                }
                // A detached trailing comment must not expand the class header either.
                """
            );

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
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.RecordDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30
    )]
    public Task Fix_body_width_stops_before_constraint_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓record C<T> where T : class { }↑
                """,
                """
                record C<T> where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 31
    )]
    public Task No_diagnostic_for_compact_body_at_exact_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                record C<T> where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 35
    )]
    public Task Fix_identifier_moves_after_complete_record_prefix_and_rebases_only_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                interface IMarker { }

                ↓public partial record class LongName<T> : IMarker where T : class;↑

                ↓public readonly partial record struct LongValue<T> : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                public partial record class
                    LongName<T>
                    : IMarker
                        where T : class;

                public readonly partial record struct
                    LongValue<T>
                    : IMarker
                        where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 10
    )]
    public Task Fix_identifier_width_never_splits_modifiers_or_record_class_keywords() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                ↓public partial record class LongName;↑
                """,
                """
                public partial record class
                    LongName;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 37,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after TypeParameterList migration supports this shared record width interaction: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265"
    )]
    public Task Fix_type_parameters_are_last_after_identifier_movement_and_empty_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                ↓public partial record class C<TFirstParameter, TSecondParameter>();↑
                """,
                """
                public partial record class
                    C<
                        TFirstParameter,
                        TSecondParameter
                    >();
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 37,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after ParameterList migration supports this shared record width interaction: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264"
    )]
    public Task Fix_positional_parameters_stop_width_before_identifier_and_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                ↓public partial record class C<T>(int First, int Second);↑
                """,
                """
                public partial record class C<T>(
                    int First,
                    int Second
                );
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 37,
        Items = ItemCount.Multiple
    )]
    public Task Fix_two_base_entries_stop_width_before_arguments_and_positional_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                record B(int First, int Second);
                interface IFirstLongMarker { }

                ↓record C<T>(int First, int Second) : B(First, Second), IFirstLongMarker;↑
                """,
                """
                record B(int First, int Second);
                interface IFirstLongMarker { }

                record C<T>(int First, int Second)
                    : B(First, Second),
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
        MaxLineLength = 36,
        Items = ItemCount.Multiple
    )]
    public Task Fix_primary_base_arguments_stop_width_before_positional_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                record B(int First, int Second);

                ↓record C<T>(int First, int Second) : B(First + Second, First + Second);↑
                """,
                """
                record B(int First, int Second);

                record C<T>(int First, int Second)
                    : B(
                        First + Second,
                        First + Second
                    );
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 29,
        Items = ItemCount.Multiple
    )]
    public Task Fix_required_base_count_chopping_survives_width_stopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                ↓record C<T>(int Value) : IOne, ITwo, IThree;↑
                """,
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                record C<T>(int Value)
                    : IOne,
                    ITwo,
                    IThree;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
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
                ↓record C<T, U>(int Value) where T : class, new() where U : class, System.IDisposable, new() { }↑
                """,
                """
                record C<T, U>(int Value)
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
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 31
    )]
    public Task No_diagnostic_for_exhausted_identifier_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                public partial record class
                    ExceptionallyLongUnbreakableRecordName;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 31,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_overlong_body_and_detached_comments() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                record C<T>
                {
                    // An unbreakable body comment must not expand the record header.
                }
                // A detached trailing comment must not expand the record header either.
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 31,
        Items = ItemCount.Multiple
    )]
    public Task Fix_base_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                record B(int Value);
                interface IMarker { }

                ↓record C<T>(int Value) : B(Value), IMarker where T : class;↑
                """,
                """
                record B(int Value);
                interface IMarker { }

                record C<T>(int Value)
                    : B(Value), IMarker
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 41,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attribute_exterior_width_before_record_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] record C<T> where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                record C<T> where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 29
    )]
    public Task No_diagnostic_one_column_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                record C<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 28
    )]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                record C<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 27
    )]
    public Task Fix_section_one_column_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                ↓record C<T> where T : class;↑
                """,
                """
                record C<T>
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 28,
        Items = ItemCount.Multiple
    )]
    public Task Fix_whole_section_width_preserves_fitting_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                ↓record C<T, U> where T : class, new() where U : class, new();↑
                """,
                """
                record C<T, U>
                    where T : class, new()
                    where U : class, new();
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_interface_entries_stop_width_before_positional_parameters_without_primary_base_stage() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                ↓record struct R<T>(T Value) : IFirstLongMarker, ISecondLongMarker;↑
                """,
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                record struct R<T>(T Value)
                    : IFirstLongMarker,
                    ISecondLongMarker;
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 38,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when ParameterList migration supports positional width after record-struct interface entries, "
        + "before identifier movement: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264"
    )]
    public Task Fix_positional_parameters_after_interface_entries_without_primary_base_stage() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                ↓record struct R<T>(T FirstValue, T SecondValue) : IFirstLongMarker, ISecondLongMarker;↑
                """,
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                record struct R<T>(
                    T FirstValue,
                    T SecondValue
                )
                    : IFirstLongMarker,
                    ISecondLongMarker;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 27,
        Items = ItemCount.Single
    )]
    public Task Fix_section_indentation_before_width_preserves_fitting_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                ↓record struct R<T>
                            where T : class, new();↑
                """,
                """
                record struct R<T>
                    where T : class, new();
                """
            );
}

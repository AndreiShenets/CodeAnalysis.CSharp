using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.RecordStructDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 45,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_one_column_below_section_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                record struct R<T>(T Value) where T : class;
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
        MaxLineLength = 44,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_at_exact_section_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                record struct R<T>(T Value) where T : class;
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
        MaxLineLength = 43,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_one_column_above_limit_moves_section_before_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                ↓record struct R<T>(T Value) where T : class;↑
                """,
                """
                record struct R<T>(T Value)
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
        MaxLineLength = 37,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_body_width_stops_before_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                ↓record struct R<T> where T : class { }↑
                """,
                """
                record struct R<T> where T : class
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
        MaxLineLength = 38,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_for_compact_body_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                record struct R<T> where T : class { }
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
        MaxLineLength = 40,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_identifier_width_keeps_keyword_pair_and_rebases_constraints_not_bases() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                interface IMarker { }

                ↓public readonly partial record struct LongName<T> : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                public readonly partial record struct
                    LongName<T>
                    : IMarker
                        where T : class;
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
        MaxLineLength = 24,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_for_exhausted_prefix_and_identifier_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                public readonly partial record struct
                    ExceptionallyLongUnbreakableRecordName;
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
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_two_interface_entries_stop_width_before_positional_parameters() =>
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
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_required_interface_count_chopping_survives_width_stopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                ↓record struct R<T>(T Value) : IOne, ITwo, IThree;↑
                """,
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                record struct R<T>(T Value)
                    : IOne,
                    ITwo,
                    IThree;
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
        MaxLineLength = 36,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_base_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                interface IMarker { }

                ↓record struct R<T>(T Value) : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                record struct R<T>(T Value)
                    : IMarker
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
        MaxLineLength = 40,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_only_overlong_clause_after_body_and_whole_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓record struct R<T, U>(T Value) where T : class where U : class, System.IDisposable, new() { }↑
                """,
                """
                record struct R<T, U>(T Value)
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new()
                { }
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
        MaxLineLength = 40,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_attribute_exterior_width_precedes_record_header_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] record struct R<T> where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                record struct R<T> where T : class { }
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
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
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
        typeof(TypeParameterListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 38,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    [Skip(
        "Re-enable when TypeParameterList migration supports record-struct identifier movement and rebasing: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265"
    )]
    public Task Fix_type_parameters_last_after_identifier_and_empty_positional_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓public partial record struct R<TFirstParameter, TSecondParameter>();↑
                """,
                """
                public partial record struct
                    R<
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
        MaxLineLength = 38,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    [Skip(
        "Re-enable when ParameterList migration supports stopping width before record-struct identifier movement: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264"
    )]
    public Task Fix_positional_parameters_stop_width_before_identifier_and_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓public partial record struct R<T>(int First, int Second);↑
                """,
                """
                public partial record struct R<T>(
                    int First,
                    int Second
                );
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
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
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

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 38,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_for_overlong_body_and_detached_comments() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                record struct R<T>
                {
                    // An unbreakable body comment must not expand the record header.
                }
                // A detached trailing comment must not expand the header either.
                """
            );
}

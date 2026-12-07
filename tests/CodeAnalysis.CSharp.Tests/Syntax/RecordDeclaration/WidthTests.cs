using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecordDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above
        )
    ]
    public Task Fix_constraint_section_stops_threshold_before_base_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                public record B(int Value);
                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public record C<T>(int Value) : B(Value), IMarker where T : class { }↑
                """,
                """
                public record B(int Value);
                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public record C<T>(int Value) : B(Value), IMarker
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above
        )
    ]
    public Task Fix_body_placement_stops_threshold_before_constraint_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                public record B(int Value);

                ↓[System.Obsolete][System.Serializable] public record C<T>(int V) : B(V) where T : class { }↑
                """,
                """
                public record B(int Value);

                [System.Obsolete]
                [System.Serializable]
                public record C<T>(int V) : B(V) where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 31
        )
    ]
    public Task No_diagnostic_for_compact_body_at_exact_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                record C<T> where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 35
        )
    ]
    public Task Fix_identifier_then_struct_keyword_move_and_rebase_base_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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

                public readonly partial record
                    struct
                    LongValue<T>
                        : IMarker
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 10
        )
    ]
    public Task Fix_record_class_keywords_and_modifiers_move_as_separate_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                ↓public partial record class LongName;↑
                """,
                """
                public
                    partial
                    record
                    class
                    LongName;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_positional_parameter_chop_stops_width_before_identifier_and_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                public record Pair<T>↓(T First, T Second)↑;
                """,
                """
                public record Pair<T>(
                    T First,
                    T Second
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 37,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_type_parameters_are_last_after_identifier_movement_and_empty_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 60,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_only_overlong_clause_expands_before_base_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                public record B(int Value);
                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public record C<T, U>(int V) : B(V), IMarker where T : class, new() where U : class, System.Collections.Generic.IEnumerable<T>, new() { }↑
                """,
                """
                public record B(int Value);
                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public record C<T, U>(int V) : B(V), IMarker
                    where T : class, new()
                    where U
                        : class,
                            System.Collections.Generic.IEnumerable<T>,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 31
        )
    ]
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
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 31,
            Trivia = TriviaKind.LineComment
        )
    ]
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
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 37,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_base_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                public record B(int Value);
                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public partial record C<T>(int Value) : B(Value), IMarker where T : class { }↑
                """,
                """
                public record B(int Value);
                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial record C<T>(int Value)
                    : B(Value), IMarker
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_attribute_separation_stops_threshold_before_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.Serializable] public record C<T>(int Value) where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.Serializable]
                public record C<T>(int Value) where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 29
        )
    ]
    public Task No_diagnostic_one_column_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                record C<T> where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 28
        )
    ]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                record C<T> where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 27
        )
    ]
    public Task Fix_section_one_column_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_whole_section_width_preserves_fitting_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 27,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_section_indentation_before_width_preserves_fitting_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Positional parameter opener join precedes width"
        )
    ]
    public Task Fix_overlong_line_after_positional_parameter_opener_join_chops_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓record LongRecordName
                    (int First, int Second);↑
                """,
                """
                record LongRecordName(
                    int First,
                    int Second
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            ExplicitUniqueAttribute = "Width applies after the empty-interior join"
        )
    ]
    public Task Fix_overlong_line_after_empty_positional_parameter_join_applies_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete] record D<T>(
                ) where T : class { }↑
                """,
                """
                [System.Obsolete]
                record D<T>() where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 36,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_entry_break_measures_base_placement_as_joined() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    ↓record D : Base
                        <int>, System.IDisposable
                    {
                        public void Dispose() { }
                    }↑

                    record Base<T> { }
                }
                """,
                """
                class C
                {
                    record D
                        : Base<int>,
                            System.IDisposable
                    {
                        public void Dispose() { }
                    }

                    record Base<T> { }
                }
                """
            );
}

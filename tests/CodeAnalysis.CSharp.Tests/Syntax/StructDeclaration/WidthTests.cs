using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StructDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above
        )
    ]
    public Task Fix_constraint_section_stops_threshold_before_interface_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓[System.Obsolete][System.Serializable] public struct S<T>(int value) : IFirst, ISecond where T : class { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                [System.Obsolete]
                [System.Serializable]
                public struct S<T>(int value) : IFirst, ISecond
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(StructDeclarationSyntax),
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
                ↓struct S<T>
                            where T : class, new();↑
                """,
                """
                struct S<T>
                    where T : class, new();
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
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
                interface IFirst { }

                ↓[System.Obsolete][System.Serializable] public struct S<T>(int v) : IFirst where T : class { }↑
                """,
                """
                interface IFirst { }

                [System.Obsolete]
                [System.Serializable]
                public struct S<T>(int v) : IFirst where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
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
                struct S<T> where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 29
        )
    ]
    public Task Fix_identifier_width_preserves_generics_and_rebases_interfaces_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                interface IMarker { }

                ↓public partial struct LongName<T> : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                public partial struct
                    LongName<T>
                        : IMarker
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_type_parameters_are_last_after_identifier_movement_and_empty_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓public partial struct S<TFirstParameter, TSecondParameter>();↑
                """,
                """
                public partial struct
                    S<
                        TFirstParameter,
                        TSecondParameter
                    >();
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 58,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_only_overlong_clause_expands_before_interface_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(58)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓[System.Obsolete][System.Serializable] public struct S<T, U>(int value) : IFirst, ISecond where T : class, new() where U : class, System.Collections.Generic.IEnumerable<T>, new() { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                [System.Obsolete]
                [System.Serializable]
                public struct S<T, U>(int value) : IFirst, ISecond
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
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 24
        )
    ]
    public Task Fix_separated_identifier_lets_keyword_move_and_stops_when_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                ↓public readonly ref struct
                    ExceptionallyLongUnbreakableStructName;↑
                """,
                """
                public readonly ref
                    struct
                    ExceptionallyLongUnbreakableStructName;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 10
        )
    ]
    public Task Fix_keyword_and_every_modifier_after_the_first_move_right_to_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                ↓public readonly ref partial struct S;↑
                """,
                """
                public
                    readonly
                    ref
                    partial
                    struct
                    S;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_primary_parameter_chop_stops_width_before_identifier_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                public readonly struct Point↓(int x, int y)↑;
                """,
                """
                public readonly struct Point(
                    int x,
                    int y
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_overlong_body_and_detached_comments() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                struct S<T>
                {
                    // An unbreakable body comment must not expand the struct header.
                }
                // A detached trailing comment must not expand the struct header either.
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 37,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_interface_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓[System.Obsolete][System.Serializable] public partial struct S<T>(int value) : IFirst, ISecond where T : class { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                [System.Obsolete]
                [System.Serializable]
                public partial struct S<T>(int value)
                    : IFirst, ISecond
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(StructDeclarationSyntax),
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
                ↓[System.Obsolete][System.Serializable] public struct S<T>(int value) where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.Serializable]
                public struct S<T>(int value) where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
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
                struct S<T> where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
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
                struct S<T> where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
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
                ↓struct S<T> where T : class;↑
                """,
                """
                struct S<T>
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(StructDeclarationSyntax),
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
                ↓struct S<T, U> where T : class, new() where U : class, new();↑
                """,
                """
                struct S<T, U>
                    where T : class, new()
                    where U : class, new();
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Primary parameter opener join precedes width"
        )
    ]
    public Task Fix_overlong_line_after_primary_parameter_opener_join_chops_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓struct LongStructName
                    (int first, int second);↑
                """,
                """
                struct LongStructName(
                    int first,
                    int second
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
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
    public Task Fix_overlong_line_after_empty_primary_parameter_join_applies_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete] struct D<T>(
                ) where T : class { }↑
                """,
                """
                [System.Obsolete]
                struct D<T>() where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(StructDeclarationSyntax),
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
                    ↓struct D : IBase
                        <int>, System.IDisposable
                    {
                        public void Dispose() { }
                    }↑

                    interface IBase<T> { }
                }
                """,
                """
                class C
                {
                    struct D
                        : IBase<int>,
                            System.IDisposable
                    {
                        public void Dispose() { }
                    }

                    interface IBase<T> { }
                }
                """
            );
}

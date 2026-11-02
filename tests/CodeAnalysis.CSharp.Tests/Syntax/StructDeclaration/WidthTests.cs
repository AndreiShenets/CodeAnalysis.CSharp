using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StructDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 55
    )]
    public Task Fix_constraint_section_stops_width_before_interface_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(55)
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
                public partial struct S<T>(int value) : IFirst, ISecond
                    where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 31
    )]
    [Skip(
        "Re-enable after ParameterList and BaseList refinement supports identifier movement after primary parameters: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264 and "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_identifier_after_primary_parameters_preserves_generics_and_rebases_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial struct LongName<T>(int x, int y) : IFirstLongMarker, ISecondLongMarker where T : class { }↑
                """,
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial struct
                    LongName<T>(
                        int x,
                        int y
                    )
                    : IFirstLongMarker,
                    ISecondLongMarker
                        where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 32,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after child-list refinement supports the complete width order: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264, "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265 and "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_type_parameters_are_last_after_full_header_width_reductions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial struct VeryLongDeclarationName<T, U>(int x, int y) : IFirstLongMarker, ISecondLongMarker where T : class where U : class { }↑
                """,
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial struct
                    VeryLongDeclarationName<
                        T,
                        U
                    >(
                        int x,
                        int y
                    )
                    : IFirstLongMarker,
                    ISecondLongMarker
                        where T : class
                        where U : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(StructDeclarationSyntax),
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
                ↓struct S<T>
                            where T : class, new();↑
                """,
                """
                struct S<T>
                    where T : class, new();
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 71
    )]
    public Task Fix_body_width_stops_before_constraint_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(71)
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
                public partial struct S<T>(int value) : IFirst, ISecond where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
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
                struct S<T> where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 29
    )]
    public Task Fix_identifier_width_preserves_generics_and_rebases_constraints_not_interfaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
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
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after TypeParameterList refinement supports expansion after identifier movement: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265"
    )]
    public Task Fix_type_parameters_are_last_after_identifier_movement_and_empty_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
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
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 31,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after ParameterList and BaseList refinement supports parameter-first stopping: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264 and "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_primary_parameters_stop_width_before_identifier_and_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial struct S<T>(int x, int y) : IFirstLongMarker, ISecondLongMarker where T : class { }↑
                """,
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial struct S<T>(
                    int x,
                    int y
                )
                    : IFirstLongMarker,
                    ISecondLongMarker
                    where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after BaseList refinement supports interface chopping before parameter expansion: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_two_interface_entries_stop_width_before_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial struct S<T>(int x, int y) : IFirstLongMarker, ISecondLongMarker where T : class { }↑
                """,
                """
                interface IFirstLongMarker { }
                interface ISecondLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial struct S<T>(int x, int y)
                    : IFirstLongMarker,
                    ISecondLongMarker
                    where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 29,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after BaseList refinement supports required count chopping alongside width stopping: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_required_interface_count_chopping_survives_width_stopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                ↓struct S<T>(int value) : IOne, ITwo, IThree;↑
                """,
                """
                interface IOne { }
                interface ITwo { }
                interface IThree { }

                struct S<T>(int value)
                    : IOne,
                    ITwo,
                    IThree;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 58,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after TypeParameterConstraintClause refinement supports selective clause expansion: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/266"
    )]
    public Task Fix_only_overlong_clause_expands_before_interface_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(58)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓[System.Obsolete][System.Serializable] public partial struct S<T, U>(int value) : IFirst, ISecond where T : class, new() where U : class, System.Collections.Generic.IEnumerable<T>, new() { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                [System.Obsolete]
                [System.Serializable]
                public partial struct S<T, U>(int value) : IFirst, ISecond
                    where T : class, new()
                    where U
                        : class,
                        System.Collections.Generic.IEnumerable<T>,
                        new()
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 24
    )]
    public Task No_diagnostic_for_exhausted_identifier_width_without_inventing_prefix_breaks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                public readonly ref struct
                    ExceptionallyLongUnbreakableStructName;
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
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
                struct S<T>
                {
                    // An unbreakable body comment must not expand the struct header.
                }
                // A detached trailing comment must not expand the struct header either.
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 37,
        Items = ItemCount.Multiple
    )]
    public Task Fix_interface_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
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
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 75,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attribute_exterior_width_stops_before_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(75)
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
                public partial struct S<T>(int value) : IFirst, ISecond where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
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
                struct S<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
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
                struct S<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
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
                ↓struct S<T> where T : class;↑
                """,
                """
                struct S<T>
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(StructDeclarationSyntax),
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
                ↓struct S<T, U> where T : class, new() where U : class, new();↑
                """,
                """
                struct S<T, U>
                    where T : class, new()
                    where U : class, new();
                """
            );
}

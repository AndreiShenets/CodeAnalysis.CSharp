using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnionDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(UnionDeclarationSyntax),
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

                ↓[System.Obsolete][System.Serializable] public union U<T>(T, int) : IFirst, ISecond where T : class { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                [System.Obsolete]
                [System.Serializable]
                public union U<T>(T, int) : IFirst, ISecond
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(UnionDeclarationSyntax),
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
                ↓union U<T>(T, int)
                            where T : class, new();↑
                """,
                """
                union U<T>(T, int)
                    where T : class, new();
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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

                ↓[System.Obsolete][System.Serializable] public union U<T>(T, int) : IFirst where T : class { }↑
                """,
                """
                interface IFirst { }

                [System.Obsolete]
                [System.Serializable]
                public union U<T>(T, int) : IFirst where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 38
        )
    ]
    public Task No_diagnostic_for_compact_body_at_exact_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                union U<T>(T, int) where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28
        )
    ]
    public Task Fix_identifier_width_preserves_case_types_and_rebases_interfaces_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                interface IMarker { }

                ↓public partial union LongName<T>(T, int) : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                public partial union
                    LongName<T>(T, int)
                        : IMarker
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(UnionDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 54,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_only_overlong_clause_expands_before_interface_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(54)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓[System.Obsolete][System.Serializable] public union U<T, V>(T, V) : IFirst, ISecond where T : class, new() where V : class, System.Collections.Generic.IEnumerable<T>, new() { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                [System.Obsolete]
                [System.Serializable]
                public union U<T, V>(T, V) : IFirst, ISecond
                    where T : class, new()
                    where V
                        : class,
                            System.Collections.Generic.IEnumerable<T>,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                ↓public readonly partial union
                    ExceptionallyLongUnbreakableUnionName(
                        int,
                        string
                    );↑
                """,
                """
                public readonly partial
                    union
                    ExceptionallyLongUnbreakableUnionName(
                        int,
                        string
                    );
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 12
        )
    ]
    public Task Fix_keyword_and_every_modifier_after_the_first_move_right_to_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                ↓public readonly partial union S(
                    int
                );↑
                """,
                """
                public
                    readonly
                    partial
                    union
                    S(
                        int
                    );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(UnionDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_case_type_chop_stops_width_before_identifier_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                public readonly union Pet↓(int, string)↑;
                """,
                """
                public readonly union Pet(
                    int,
                    string
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                union U<T>(T, int)
                {
                    // An unbreakable body comment must not expand the union header.
                }
                // A detached trailing comment must not expand the union header either.
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(UnionDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 33,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_interface_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓[System.Obsolete][System.Serializable] public partial union U<T>(T, int) : IFirst, ISecond where T : class { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                [System.Obsolete]
                [System.Serializable]
                public partial union U<T>(T, int)
                    : IFirst, ISecond
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(UnionDeclarationSyntax),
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
                ↓[System.Obsolete][System.Serializable] public union U<T>(T, int) where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.Serializable]
                public union U<T>(T, int) where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At
        )
    ]
    public Task No_diagnostic_at_threshold_excluding_indentation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                union Abcdefghij(int, string, long, double, char);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above
        )
    ]
    public Task Fix_one_column_above_threshold() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓union Pets<T>(T, string) where T : class, new() { }↑
                }
                """,
                """
                class C
                {
                    union Pets<T>(T, string) where T : class, new()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 31
        )
    ]
    public Task No_diagnostic_one_column_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                union U<T>(T) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                union U<T>(T) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 29
        )
    ]
    public Task Fix_section_one_column_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓union U<T>(T) where T : class;↑
                """,
                """
                union U<T>(T)
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(UnionDeclarationSyntax),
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
                ↓union U<T, V>(T, V) where T : class, new() where V : class, new();↑
                """,
                """
                union U<T, V>(T, V)
                    where T : class, new()
                    where V : class, new();
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Case-type opener join precedes width"
        )
    ]
    public Task Fix_overlong_line_after_case_type_opener_join_chops_case_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓union LongUnionName
                    (int, string, long);↑
                """,
                """
                union LongUnionName(
                    int,
                    string,
                    long
                );
                """
            );
}

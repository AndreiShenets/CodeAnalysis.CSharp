using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassDeclaration;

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
        MaxLineLength = 56
    )]
    public Task Fix_constraint_section_stops_width_before_base_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(56)
            .VerifyAsync(
                """
                public class B(int value);

                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int value) : B(value), IMarker where T : class { }↑
                """,
                """
                public class B(int value);

                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(int value) : B(value), IMarker
                    where T : class
                { }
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
        MaxLineLength = 30
    )]
    [Skip(
        "Re-enable after ArgumentList, ParameterList and BaseList refinement supports this composed width order: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259, "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264 and "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_identifier_after_primary_parameters_preserves_generics_and_rebases_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class LongName<T>(int x, int y) : B(x + y + x + y + x, x + y + x + y + x), IFirstLongMarker where T : class { }↑
                """,
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class
                    LongName<T>(
                        int x,
                        int y
                    )
                    : B(
                        x + y + x + y + x,
                        x + y + x + y + x
                    ),
                    IFirstLongMarker
                        where T : class
                { }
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
        MaxLineLength = 32,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after child-list refinement supports the complete width order: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259, "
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
                public class B(int x, int y);

                interface IFirstLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class VeryLongDeclarationName<T, U>(int x, int y) : B(x + y + x + y + x, x + y + x + y + x), IFirstLongMarker where T : class where U : class { }↑
                """,
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class
                    VeryLongDeclarationName<
                        T,
                        U
                    >(
                        int x,
                        int y
                    )
                    : B(
                        x + y + x + y + x,
                        x + y + x + y + x
                    ),
                    IFirstLongMarker
                        where T : class
                        where U : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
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
                ↓class C<T>
                            where T : class, new();↑
                """,
                """
                class C<T>
                    where T : class, new();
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
        MaxLineLength = 72
    )]
    public Task Fix_body_width_stops_before_constraint_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(72)
            .VerifyAsync(
                """
                public class B(int value);

                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int value) : B(value), IMarker where T : class { }↑
                """,
                """
                public class B(int value);

                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(int value) : B(value), IMarker where T : class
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
        "Re-enable after TypeParameterList refinement supports expansion after identifier movement: "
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
        "Re-enable after ArgumentList, ParameterList and BaseList refinement supports parameter-first stopping: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259, "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264 and "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_primary_parameters_stop_width_before_identifier_and_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int x, int y) : B(x + y + x + y + x, x + y + x + y + x), IFirstLongMarker where T : class { }↑
                """,
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(
                    int x,
                    int y
                )
                    : B(
                        x + y + x + y + x,
                        x + y + x + y + x
                    ),
                    IFirstLongMarker
                    where T : class
                { }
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
        MaxLineLength = 39,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after BaseList refinement supports entry chopping before argument and parameter expansion: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_two_base_entries_stop_width_before_arguments_and_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int x, int y) : B(x + y + x, x + y + x), IFirstLongMarker where T : class { }↑
                """,
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(int x, int y)
                    : B(x + y + x, x + y + x),
                    IFirstLongMarker
                    where T : class
                { }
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
        MaxLineLength = 39,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after ArgumentList and BaseList refinement supports argument expansion before primary parameters: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259 and "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
    )]
    public Task Fix_primary_base_arguments_stop_width_before_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int x, int y) : B(x + y + x + y + x, x + y + x + y + x), IFirstLongMarker where T : class { }↑
                """,
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(int x, int y)
                    : B(
                        x + y + x + y + x,
                        x + y + x + y + x
                    ),
                    IFirstLongMarker
                    where T : class
                { }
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
    [Skip(
        "Re-enable after BaseList refinement supports required count chopping alongside width stopping: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270"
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
        MaxLineLength = 59,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable after TypeParameterConstraintClause refinement supports selective clause expansion: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/266"
    )]
    public Task Fix_only_overlong_clause_expands_before_base_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(59)
            .VerifyAsync(
                """
                public class B(int value);

                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T, U>(int value) : B(value), IMarker where T : class, new() where U : class, System.Collections.Generic.IEnumerable<T>, new() { }↑
                """,
                """
                public class B(int value);

                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T, U>(int value) : B(value), IMarker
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
        typeof(ClassDeclarationSyntax),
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
                public abstract partial class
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
        MaxLineLength = 36,
        Items = ItemCount.Multiple
    )]
    public Task Fix_base_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                public class B(int value);

                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int value) : B(value), IMarker where T : class { }↑
                """,
                """
                public class B(int value);

                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(int value)
                    : B(value), IMarker
                    where T : class
                { }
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
        MaxLineLength = 76,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attribute_exterior_width_stops_before_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(76)
            .VerifyAsync(
                """
                public class B(int value);

                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int value) : B(value), IMarker where T : class { }↑
                """,
                """
                public class B(int value);

                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(int value) : B(value), IMarker where T : class { }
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

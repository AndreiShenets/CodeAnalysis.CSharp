using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ClassDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_primary_parameter_join_removes_header_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    (int value) where T : class;↑
                """,
                """
                class C<T>(int value) where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_protected_primary_parameter_opener_uses_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class
                    C<T> // primary parameters
                (int value) where T : class;↑
                """,
                """
                class
                    C<T> // primary parameters
                    (int value)
                        where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_detached_type_parameter_opener_keeps_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class
                    C
                <T,
                U> where T : class where U : class;↑
                """,
                """
                class
                    C
                    <
                        T,
                        U
                    >
                        where T : class
                        where U : class;
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_base_entry_count_expansion_reconciles_class_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }

                ↓class C<T> : IFirst, ISecond, IThird where T : class;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }

                class C<T>
                    : IFirst,
                    ISecond,
                    IThird
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_trailing_base_colon_preserves_placement_and_chops_entries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B(int value);

                interface IMarker { }

                ↓class C<T>() :
                B(1), IMarker where T : class;↑
                """,
                """
                class B(int value);

                interface IMarker { }

                class C<T>() :
                    B(1),
                    IMarker
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeArgumentListSyntax),
        typeof(PrimaryConstructorBaseTypeSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_generic_base_normalization_reconciles_entries_and_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B<T, U>(int value);

                interface IMarker { }

                ↓class C<T>(int value) : B<T,
                int>(value), IMarker where T : class;↑
                """,
                """
                class B<T, U>(int value);

                interface IMarker { }

                class C<T>(int value)
                    : B<
                        T,
                        int
                    >(value),
                    IMarker
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_multiline_clause_alone_expands_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T> where T
                        : class;↑
                """,
                """
                class C<T>
                    where T
                        : class;
                """
            );

    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_base_child_join_keeps_fitting_section_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B(int value);

                class C<T>() : ↓B
                    (1)↑ where T : class;
                """,
                """
                class B(int value);

                class C<T>() : B(1) where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_section_after_canonical_base_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    : System.Collections.Generic.List<T>
                where T : class;↑
                """,
                """
                class C<T>
                    : System.Collections.Generic.List<T>
                    where T : class;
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
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_fitting_inline_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }

            class C<T> : IFirst, ISecond where T : class, System.IDisposable, new() { }

            class D<T, U> where T : class where U : struct { }

            class E { }
            """
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_aligned_nested_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Outer
            {
                class C<T, U>
                    where T : class
                    where U
                        : class,
                        new()
                { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_single_clause_start_through_class_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                where T : class
                { }↑
                """,
                """
                class C<T>
                    where T : class
                { }
                """
            );

    // A bodyless declaration isolates section placement from braced-body placement.
    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_fitting_clauses_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U, V> where T : class where U : class where V : class;↑
                """,
                """
                class C<T, U, V>
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_mixed_clause_starts_expand_the_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class
                    where U : class;↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_sibling_starts_and_guarding_comment_use_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U, V>
                    where T
                        : class,
                        new() where U : class,
                new()
                /* sibling
                  explanation */ where V : class
                { }↑
                """,
                """
                class C<T, U, V>
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new()
                    /* sibling
                      explanation */
                    where V : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_primary_parameter_normalization_reconciles_attributes_base_and_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class B(int value);

                ↓[System.Obsolete][System.Serializable] class C<T>(int first,
                int second) : B(first) where T : class;↑
                """,
                """
                class B(int value);

                [System.Obsolete]
                [System.Serializable]
                class C<T>(
                    int first,
                    int second
                )
                    : B(first)
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_type_parameter_normalization_reconciles_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T,
                U> where T : class where U : class;↑
                """,
                """
                class C<
                    T,
                    U
                >
                    where T : class
                    where U : class;
                """
            );
}

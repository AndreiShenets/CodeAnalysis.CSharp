using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DelegateDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_single_clause_start_is_discovered_by_delegate() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T>()
                where T : class;↑
                """,
                """
                delegate void D<T>()
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_return_type_places_section_without_rewriting_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate System.Collections.Generic.IEnumerable<
                    T
                > D<T>() where T : class;↑
                """,
                """
                delegate System.Collections.Generic.IEnumerable<
                    T
                > D<T>()
                        where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_inline_headers_spacing_and_fitting_constraint_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate  void  D( int value ) ;
            delegate void E<T>() where T : class, System.IDisposable, new();
            delegate U F<in T, out U>(T value) /* header */ where T : class /* sibling */ where U : class;
            """
        );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_flat_header_continuations_and_standalone_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            public
                delegate
                void
                D
                <T>(T value)
                    where T : class
            ;
            """
        );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_continuations_gaps_and_parameter_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓public

                 delegate
                 void

                  D<T>
                  (T value);↑
                """,
                """
                public
                    delegate
                    void
                    D<T>(T value);
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_join_removes_only_multiline_trigger_before_attribute_and_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] delegate void D<T>

                  (T value) where T : class;↑
                """,
                """
                [System.Obsolete] delegate void D<T>(T value) where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_detached_generic_opener_preserves_list_interior_and_rejoins_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate U D
                  <in T, out U>
                  (T value) where T : class where U : class;↑
                """,
                """
                delegate U D
                    <in T, out U>(T value)
                    where T : class
                    where U : class;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_fitting_clauses_expand_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U, V>() where T : class where U : class where V : class;↑
                """,
                """
                delegate void D<T, U, V>()
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_mixed_section_starts_and_gaps_preserve_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() where T : class


                        where U : class, new();↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class, new();
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_clause_separates_sibling_from_its_last_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                    where T
                        : class,
                        new() where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T
                        : class,
                        new()
                    where U : class;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_canonical_parameter_child_triggers_section_and_attribute_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] delegate void D<T>(
                    T value
                ) where T : class;↑
                """,
                """
                [System.Obsolete]
                delegate void D<T>(
                    T value
                )
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_standalone_semicolon_is_declaration_aligned_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] public delegate void D()

                      ;↑
                """,
                """
                [System.Obsolete]
                public delegate void D()
                ;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_header_around_independently_formatted_parameter_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate
                 void
                  D(int first, int second);↑
                """,
                """
                delegate
                    void
                    D(int first, int second);
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 60,
        Items = ItemCount.Single
    )]
    public Task Fix_parameter_child_expansion_reconciles_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓delegate void D<T>(string value = nameof(System.String)) where T : class;↑
                """,
                """
                delegate void D<T>(
                    string value = nameof(
                        System.String
                    )
                )
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Diagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Diagnostic_for_parent_only_header_violation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓delegate
             void
              D(int first, int second);↑
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.RecordStructDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_for_fitting_body_and_readonly_positional_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            record struct R<T> : IFirst, ISecond /* header */ where T : class { }
            readonly partial record struct S<T, U>(T Value) where T : class where U : struct;
            readonly partial record struct S<T, U>;
            """
        );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_authored_modifier_and_keyword_breaks_use_flat_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓public

                readonly partial record
                struct
                Point(int X);↑
                """,
                """
                public
                    readonly partial record
                    struct
                    Point(int X);
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_positional_parameter_join_removes_header_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>

                    (T Value) where T : class;↑
                """,
                """
                record struct R<T>(T Value) where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_protected_positional_opener_and_name_relative_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct
                    R<T> // positional parameters
                (T Value) where T : class;↑
                """,
                """
                record struct
                    R<T> // positional parameters
                    (T Value)
                        where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_detached_type_parameter_opener_keeps_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct
                    R
                <T, U> where T : class where U : struct;↑
                """,
                """
                record struct
                    R
                    <T, U>
                        where T : class
                        where U : struct;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_three_clauses_expand_section_and_move_compact_body_intact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U, V> where T : class where U : struct where V : class  { };↑
                """,
                """
                record struct R<T, U, V>
                    where T : class
                    where U : struct
                    where V : class
                { };
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_mixed_sibling_starts_expand_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U> where T : class
                    where U : struct;↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : struct;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_single_clause_start_through_record_struct_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>
                where T : class;↑
                """,
                """
                record struct R<T>
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_multiline_clause_alone_expands_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T> where T
                        : class;↑
                """,
                """
                record struct R<T>
                    where T
                        : class;
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_multiline_interface_list_placement_preserves_entry_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface IFirst<T, U> { }
                interface ISecond { }

                ↓record struct R<T>(T Value) : IFirst<T, int>,
                    ISecond where T : class;↑
                """,
                """
                interface IFirst<T, U> { }
                interface ISecond { }

                record struct R<T>(T Value)
                    : IFirst<T, int>,
                    ISecond
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_base_section_and_attributes_after_canonical_positional_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] readonly record struct R<T>(
                    [property: System.Obsolete] T First,
                    [field: System.NonSerialized] int Second,
                    [param: System.Runtime.InteropServices.In] int Third
                ) : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                readonly record struct R<T>(
                    [property: System.Obsolete] T First,
                    [field: System.NonSerialized] int Second,
                    [param: System.Runtime.InteropServices.In] int Third
                )
                    : IMarker
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_section_after_canonical_type_parameters_and_trailing_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface IMarker { }

                ↓record struct R<
                    T,
                    U
                > :
                    IMarker /* header */ where T : class where U : struct;↑
                """,
                """
                interface IMarker { }

                record struct R<
                    T,
                    U
                > :
                    IMarker /* header */
                    where T : class
                    where U : struct;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment | TriviaKind.Documentation,
        Gaps = Gap.MultipleBlankLines,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_comment_only_body_and_guarded_standalone_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Exact record documentation.</summary>
                ↓record struct R(int Value)


                  { // opener

                /* body
                  detail */

                  }

                  // terminator
                  ;↑
                """,
                """
                /// <summary>Exact record documentation.</summary>
                record struct R(int Value)
                { // opener
                    /* body
                      detail */
                }
                // terminator
                ;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_body_and_semicolon_boundaries_after_final_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>
                where T : class // final clause

                  // body guard

                  { }

                  ;↑
                """,
                """
                record struct R<T>
                    where T : class // final clause
                // body guard
                { }
                ;
                """
            );
}

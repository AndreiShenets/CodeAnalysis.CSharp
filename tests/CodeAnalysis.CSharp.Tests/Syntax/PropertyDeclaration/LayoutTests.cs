using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_preformatted_multiline_generic_property_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >
                    Value => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_generic_property_type_separates_modifiers_and_name_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public System.Collections.Generic.Dictionary<
                        string,
                        int
                    > Value => null;↑
            }
            """,
            """
            class C
            {
                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >
                    Value => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_accessors_and_authored_arrow_placements() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] public int Compact { get; set; }

                public
                    int Trailing => 0;

                public int Leading
                    => 0;

                public int SeparatedExpression =>
                    0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_leading_initializers_after_multiline_accessors() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int Inline
                {
                    get;
                    set;
                } = 1;

                public int Leading
                {
                    get;
                    set;
                }
                    = 1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia =
                TriviaKind.Documentation
                | TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_when_only_attribute_contents_and_documentation_are_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /// <summary>
                /// Exact documentation.
                /// </summary>
                [
                    System.Obsolete(/* attribute
             exact */
                        "old"
                    )
                ]
                public int P { get; set; }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_flat_header_continuations_place_and_expand_compact_accessor_list_at_nested_property_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Outer
            {
                interface I
                {
                    ↓public

            static

                            abstract

            System.Int32

            Value { get; }↑
                }
            }
            """,
            """
            class Outer
            {
                interface I
                {
                    public
                        static
                        abstract
                        System.Int32
                        Value
                    {
                        get;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_preformatted_multiline_accessor_list_moves_intact_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete][System.CLSCompliant(false)] public int P {
                    get;
                    set;
                }↑
            }
            """,
            """
            class C
            {
                [System.Obsolete]
                [System.CLSCompliant(false)]
                public int P
                {
                    get;
                    set;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Documentation | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_attribute_sequence_removes_list_gaps_and_keeps_compact_accessor_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                /// <summary>Exact documentation.</summary>
                ↓[System.Obsolete]

                [System.CLSCompliant(false)] /* attached */ public int P { get; set; }↑
            }
            """,
            """
            class C
            {
                /// <summary>Exact documentation.</summary>
                [System.Obsolete]
                [System.CLSCompliant(false)] /* attached */
                public int P { get; set; }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_arrow_exteriors_use_property_continuation_without_editing_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int Guarded /* header
             exact */ => 0;↑

                ↓int Leading

                            => 0;↑
            }
            """,
            """
            class C
            {
                int Guarded /* header
             exact */
                    => 0;

                int Leading
                    => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_initializer_starts_and_standalone_terminators_use_distinct_property_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int Arrow =>
                    0


                        /* terminator */ ;↑

                ↓public int Initialized { get; }


            = 1


                        ;↑
            }
            """,
            """
            class C
            {
                int Arrow =>
                    0
                /* terminator */
                ;

                public int Initialized { get; }
                    = 1
                ;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_separated_identifiers_follow_specifier_start_not_property_or_terminal_dot_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I
            {
                int First { get; }
                int Second { get; }
            }

            class C : I
            {
                ↓int I.
            First => 0;↑

                ↓int
                    I
                        .
            Second => 0;↑
            }
            """,
            """
            interface I
            {
                int First { get; }
                int Second { get; }
            }

            class C : I
            {
                int I.
                    First => 0;

                int
                    I
                        .
                        Second => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_name_start_preserves_preformatted_ref_readonly_type_and_inline_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int value;

                ↓public ref
                    readonly
                    int
            Value => ref value;↑
            }
            """,
            """
            class C
            {
                static int value;

                public ref
                    readonly
                    int
                    Value => ref value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_lone_initializer_equals_joins_accessor_list_and_value_moves_to_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public int P { get; }
                    =

              1;↑
            }
            """,
            """
            class C
            {
                public int P { get; } =
                    1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_attributes_header_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            interface I
            {
                int Q { get; }
            }

            class C : I
            {
                ↓[A]	[B(false)]  public  static  int	P  { get; }  = 1 	;↑

                ↓int  I.	Q  => 1 	;↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            interface I
            {
                int Q { get; }
            }

            class C : I
            {
                [A][B(false)] public static int P { get; } = 1;

                int I.Q => 1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_around_accessor_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete]public int P{ get; }= 1;↑

                ↓System.Collections.Generic.List<int>Q=> null;↑
            }
            """,
            """
            class C
            {
                [System.Obsolete] public int P { get; } = 1;

                System.Collections.Generic.List<int> Q => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_array_type_break_keeps_header_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    public ↓int
                        []↑ P => [];
                }
                """,
                """
                class C
                {
                    public int[] P => [];
                }
                """
            );
}

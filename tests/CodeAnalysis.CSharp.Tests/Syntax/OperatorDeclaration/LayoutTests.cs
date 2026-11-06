using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OperatorDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(OperatorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_static_checked_and_instance_operators_with_authored_spacing() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public static C operator  -( C value )  =>  value;
                public static C operator checked -(C value) => value;
                public static C operator >>>(C value, int count) => value;
                public void operator +=(C other) { }
                public void operator checked +=(C other) { }
                public void operator ++() { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(OperatorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_flat_continuations_and_comment_guarded_parameter_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    static
                    C
                    operator
                    - // operand
                    (C value)
                    => value;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(OperatorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_continuations_gaps_and_parameter_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public

                  static
                            C

                   operator
                                -

                      (C value) => value;↑
                }
                """,
                """
                class C
                {
                    public
                        static
                        C
                        operator
                        -(C value) => value;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_return_type_separates_modifiers_and_operator_component() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Collections.Generic.IEnumerable<
                            C
                        > operator -(C value) => null;↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Collections.Generic.IEnumerable<
                            C
                        >
                        operator -(C value) => null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attribute_sequence_separates_from_multiline_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] public
                        static C operator -(C value) => value;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public
                        static C operator -(C value) => value;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_multiline_header_moves_compact_empty_body_intact_to_first_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                        void operator ++() {}↑
                }
                """,
                """
                class C
                {
                    public
                        void operator ++()
                    {}
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_preformatted_multiline_body_moves_intact_below_single_line_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public void operator ++() {
                        return;
                    }↑
                }
                """,
                """
                class C
                {
                    public void operator ++()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_header_comment_requires_leading_arrow_without_changing_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static C operator -(C value) /* header
                 exact */ => value;↑
                }
                """,
                """
                class C
                {
                    public static C operator -(C value) /* header
                 exact */
                        => value;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(OperatorDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_standalone_semicolons_after_bodyless_header_and_arrow_use_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I<T> where T : I<T>
                {
                    ↓static abstract T operator -(T value)

                          ;↑

                    ↓static virtual T operator +(T value)
                        => value
                          ;↑
                }
                """,
                """
                interface I<T> where T : I<T>
                {
                    static abstract T operator -(T value)
                    ;

                    static virtual T operator +(T value)
                        => value
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ExplicitInterfaceSpecifierSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_continued_specifier_with_separated_operator_at_specifier_baseline_plus_one() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T> where T : I<T>
            {
                static abstract T operator -(T value);

                static abstract T operator +(T value);
            }

            class C : I<C>
            {
                static C
                    I<C>.
                        operator -(C value) => value;

                static C I<C>
                    .operator +(C value) => value;
            }
            """
        );
}

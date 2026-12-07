using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConversionOperatorDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_compact_conversions_and_exterior_comment_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete]
                public static implicit operator int(C value) => 0; /* exterior
             exact */

                public static explicit operator string(C value) => null;
                public static explicit operator checked string(C value) => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_flat_continuations_and_comment_guarded_parameter_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    static
                    explicit
                    operator
                    checked
                    string // operand
                    (C value)
                    => null;

                public static explicit operator string(C value) => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_continuations_gaps_and_parameter_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public

                  static
                            implicit

                   operator
                                int

                      (C value) => 0;↑
                }
                """,
                """
                class C
                {
                    public
                        static
                        implicit
                        operator
                        int(C value) => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_protected_parameter_opener_uses_flat_continuation_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator int // operand

                              (C value) => 0;↑
                }
                """,
                """
                class C
                {
                    public static implicit operator int // operand
                        (C value) => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_conversion_type_moves_alone_to_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator System.Collections.Generic.List<
                            C
                        >(C value) => null;↑
                }
                """,
                """
                class C
                {
                    public static implicit operator
                        System.Collections.Generic.List<
                            C
                        >(C value)
                            => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_conversion_separates_attributes_and_preserves_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] public static explicit operator int(C x)
                        => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public static explicit operator int(C x)
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_header_moves_preformatted_body_intact_to_first_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                        static implicit operator int(C x) {
                        return 0;
                    }↑
                }
                """,
                """
                class C
                {
                    public
                        static implicit operator int(C x)
                    {
                        return 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_standalone_semicolons_after_bodyless_header_and_arrow_use_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I<T> where T : I<T>
                {
                    ↓static abstract implicit operator int(T value)

                          ;↑

                    ↓static virtual explicit operator long(T value)
                        => 0
                          ;↑
                }
                """,
                """
                interface I<T> where T : I<T>
                {
                    static abstract implicit operator int(T value)
                    ;

                    static virtual explicit operator long(T value)
                        => 0
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_continued_specifier_with_separated_operator_at_specifier_baseline_plus_one() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T> where T : I<T>
            {
                static abstract implicit operator int(T value);

                static abstract explicit operator long(T value);
            }

            class C : I<C>
            {
                static implicit
                    I<C>.
                        operator int(C value) => 0;

                static explicit I<C>
                    .operator long(C value) => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_implementation_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;

            class C
            {
                ↓[A]public static implicit operator int(C x)=> 0;↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;

            class C
            {
                [A] public static implicit operator int(C x) => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_implementation_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;

            interface I<T> where T : I<T>
            {
                static abstract implicit operator short(T x);
            }

            class C : I<C>
            {
                ↓[A]  	 public  static  implicit  operator  int  (C x)  => 0  ;↑

                ↓public  static  explicit  operator  checked  long  (C x)  => 0  ;↑

                public static explicit operator long(C x) => 0;

                ↓static implicit  I<C>.  operator short(C x) => 0;↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;

            interface I<T> where T : I<T>
            {
                static abstract implicit operator short(T x);
            }

            class C : I<C>
            {
                [A] public static implicit operator int(C x) => 0;

                public static explicit operator checked long(C x) => 0;

                public static explicit operator long(C x) => 0;

                static implicit I<C>.operator short(C x) => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_type_break_keeps_header_and_arrow_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    public static implicit operator ↓int
                        []↑(C c) => [];
                }
                """,
                """
                class C
                {
                    public static implicit operator int[](C c) => [];
                }
                """
            );
}

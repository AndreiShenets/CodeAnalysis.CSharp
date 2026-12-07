using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameter;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TypeParameterSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_attributes_variance_and_separated_identifier() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<[A] in T, [A][B] out U>
            { }

            interface J<
                [A][B] in T,
                out
                    U
            >
            { }

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_identifier_uses_entry_continuation_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I<
                ↓out
            T↑,
                ↓[A] in

                        U↑
            >
            { }

            class AAttribute : System.Attribute;
            """,
            """
            interface I<
                out
                    T,
                [A]
                in
                    U
            >
            { }

            class AAttribute : System.Attribute;
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_physical_attribute_sequence_splits_whole_sequence_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M<
                    ↓[A]

                    [B] T↑,
                    ↓[A][B]

            U↑
                >()
                { }
            }

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;
            """,
            """
            class C
            {
                void M<
                    [A]
                    [B]
                    T,
                    [A]
                    [B]
                    U
                >()
                { }
            }

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_variance_boundary_comments_stay_with_their_tokens_at_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I<
                ↓out // variance
            // identifier
            T↑
            >
            { }
            """,
            """
            interface I<
                out // variance
                    // identifier
                    T
            >
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I<↓[A][B]in T↑, ↓[A]out U↑, ↓[A]V↑>
            { }

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;
            """,
            """
            interface I<[A][B] in T, [A] out U, [A] V>
            { }

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_between_attributes_variance_and_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I<↓[A]  [B]  in	 T↑, ↓[A]  out  U↑, ↓[A]  V↑>
            { }

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;
            """,
            """
            interface I<[A][B] in T, [A] out U, [A] V>
            { }

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;
            """
        );
}

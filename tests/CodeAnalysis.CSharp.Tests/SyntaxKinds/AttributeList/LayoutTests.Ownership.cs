using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class LayoutTests
{
    [Test]
    [TestArea(
        typeof(EnumDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_unattributed_enum_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            enum E {
            First, Second
                  }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_struct_separates_attribute_and_formats_supported_descendant() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] struct S
                {
                    void M() { return; }
                }↑
                """,
                """
                [System.Obsolete]
                struct S
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment | TriviaKind.Literal
    )]
    public Task Fix_preserves_argument_literal_and_code_attached_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete(/* exact
                 interior

                   stays */ @"first

                  last", false)] void M() { }
                }↑
                """,
                """
                class C
                {
                    [
                        System.Obsolete(/* exact
                 interior

                   stays */ @"first

                  last", false)
                    ]
                    void M() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeTargetSpecifierSyntax),
        typeof(AttributeListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_preserves_multiline_target_identifier_colon_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [return /* target
                 exact */

                  : System.Diagnostics.CodeAnalysis.MaybeNull] string M() => null;
                }↑
                """,
                """
                class C
                {
                    [return /* target
                 exact */

                  :
                        System.Diagnostics.CodeAnalysis.MaybeNull
                    ]
                    string M() => null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_nameof_descendant_remains_reachable_through_attribute_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(nameof(
                 System.String))]
                struct S { }↑
                """,
                """
                [
                    System.Obsolete(nameof(
                        System.String
                    ))
                ]
                struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeArgumentListSyntax),
        typeof(AttributeListSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_opaque_attribute_argument_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete(
              "delegated",

                   false)
            ]
            struct S { }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(AttributeSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_opaque_attribute_name_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.

             Obsolete
            ]
            struct S { }
            """
        );
}

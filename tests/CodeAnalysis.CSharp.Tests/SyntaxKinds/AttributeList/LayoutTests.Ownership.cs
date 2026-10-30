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
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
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
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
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
        typeof(CompilationUnitSyntax),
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
                ↓[assembly: System.Reflection.AssemblyTitle(/* exact
                 interior

                   stays */ @"first

                  last")]↑
                """,
                """
                [assembly:
                    System.Reflection.AssemblyTitle(/* exact
                 interior

                   stays */ @"first

                  last")
                ]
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
                ↓[assembly /* target
                 exact */

                  : System.CLSCompliant(true)]↑
                """,
                """
                [assembly /* target
                 exact */

                  :
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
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
                ↓[assembly: System.Reflection.AssemblyTitle(nameof(
                 System.String))]↑
                """,
                """
                [assembly:
                    System.Reflection.AssemblyTitle(nameof(
                        System.String
                    ))
                ]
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
            [assembly:
                System.Reflection.AssemblyMetadata(
              "delegated",

                   "value")
            ]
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
            [assembly:
                System.

             Reflection.AssemblyTitle("")
            ]
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment | TriviaKind.Literal
        )
    ]
    public Task Fix_preserves_argument_literal_and_code_attached_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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

                   stays */
                        @"first

                  last"
                    )
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeTargetSpecifierSyntax),
            typeof(AttributeListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_comment_separated_target_colon_removes_gap_and_keeps_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_nameof_descendant_remains_reachable_through_attribute_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly: System.Reflection.AssemblyTitle(nameof(
                 System.String))]↑
                """,
                """
                [assembly:
                    System.Reflection.AssemblyTitle(
                        nameof(
                            System.String
                        )
                    )
                ]
                """
            );
}

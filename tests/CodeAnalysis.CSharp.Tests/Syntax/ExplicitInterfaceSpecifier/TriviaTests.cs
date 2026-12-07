using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExplicitInterfaceSpecifier;

public class TriviaTests
{
    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_trailing_multiline_comment_separates_dot_at_specifier_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    void ↓System.IDisposable /* interface
                                               explanation */ .↑Dispose()
                    { }
                }
                """,
                """
                class C : System.IDisposable
                {
                    void System.IDisposable /* interface
                                               explanation */
                        .Dispose()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_standalone_comment_guarding_dot_uses_dot_baseline_without_adding_a_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    void
                        ↓System.IDisposable

                // terminal dot

                .↑Dispose()
                    { }
                }
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable
                            // terminal dot
                            .Dispose()
                    { }
                }
                """
            );
}

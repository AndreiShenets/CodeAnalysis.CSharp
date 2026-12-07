using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExplicitInterfaceSpecifier;

public class LayoutTests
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
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_inline_specifier_dot_removes_gap_and_preserves_code_line_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    void ↓System.IDisposable

                .↑Dispose()
                    { }
                }
                """,
                """
                class C : System.IDisposable
                {
                    void System.IDisposable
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
            ExplicitUniqueAttribute = "Continued specifier establishes the separated terminal-dot baseline"
        )
    ]
    public Task Fix_continued_specifier_dot_uses_starting_line_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    void
                        ↓System.IDisposable
                .↑Dispose()
                    { }
                }
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable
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
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_and_separated_terminal_dots_without_joining() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C : System.IDisposable, System.ICloneable
            {
                void System.IDisposable.Dispose() { }

                object System.ICloneable
                    .Clone() => this;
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
            ExplicitUniqueAttribute = "Alias-qualified name interiors neither reset the baseline nor move with the dot"
        )
    ]
    public Task Fix_terminal_dot_preserves_multiline_alias_qualified_name_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N
                {
                    interface I
                    {
                        void M();
                    }
                }

                class C : N.I
                {
                    void
                        ↓global:: // alias
                            N. // namespace
                            I
                .↑M()
                    { }
                }
                """,
                """
                namespace N
                {
                    interface I
                    {
                        void M();
                    }
                }

                class C : N.I
                {
                    void
                        global:: // alias
                            N. // namespace
                            I
                            .M()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            ExplicitUniqueAttribute =
                "Multiline delegated name alone does not separate the terminal dot or following identifier"
        )
    ]
    public Task No_diagnostic_for_inline_dot_and_identifier_after_multiline_name() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C : System.IDisposable
            {
                void
                    System. // namespace
                        IDisposable.Dispose()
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
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_name_and_terminal_dot() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C : System.IDisposable
            {
                void ↓System.IDisposable 	.↑Dispose() { }
            }
            """,
            """
            class C : System.IDisposable
            {
                void System.IDisposable.Dispose() { }
            }
            """
        );
}

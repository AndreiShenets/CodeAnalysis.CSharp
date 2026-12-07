using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MethodDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_preformatted_parameter_list_requires_attribute_section_and_arrow_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] int M<T>(
                        int first,
                        int second
                    ) where T : class => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    int M<T>(
                        int first,
                        int second
                    )
                        where T : class
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_preformatted_multiline_body_moves_intact_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M() {
                        return;
                    }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_constraint_comment_terminator_uses_first_header_baseline_not_continued_name_or_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class Outer
                {
                    interface I
                    {
                        ↓void
                            M<T>()
                                where T : class /* constraint
                 unchanged */;↑
                    }
                }
                """,
                """
                class Outer
                {
                    interface I
                    {
                        void
                            M<T>()
                                where T : class /* constraint
                 unchanged */
                        ;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_adjacent_declaration_placement_does_not_wrap_fitting_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T>() where T : class { } int exceptionallyLongAdjacentFieldName;
                }↑
                """,
                """
                class C
                {
                    void M<T>() where T : class { }
                    int exceptionallyLongAdjacentFieldName;
                }
                """
            );
}

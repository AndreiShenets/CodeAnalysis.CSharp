using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SharedRules.EntrySpacing;

public class TriviaTests
{
    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.MultilineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_separates_entries_outside_leading_and_trailing_comment_groups() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class A { }
            // First before gap

            /* center multiine

            end */

            // Last after gap
            class B
            {
            } /* trailing 
            trivia */
            class C { }↑
            """,
            """
            class A { }

            // First before gap

            /* center multiine

            end */

            // Last after gap
            class B
            {
            } /* trailing 
            trivia */

            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_places_class_gaps_on_both_sides_of_region_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class A { }
            #region Types
            class B { }
            #endregion
            class C { }↑
            """,
            """
            class A { }

            #region Types
            
            class B { }
            
            #endregion

            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
            Gaps = Gap.NoBlankLines,
            Branch = ConditionalBranch.First
        )
    ]
    public Task Fix_separates_active_class_and_conditional_group_preserving_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class A { }
            #if true
            class B { }
            #else
                class Disabled { } class AlsoDisabled { }
            #endif
            class C { }↑
            """,
            """
            class A { }

            #if true
            
            class B { }
            
            #else
                class Disabled { } class AlsoDisabled { }
            #endif

            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.MultilineComment
                | TriviaKind.Directive
                | TriviaKind.LineComment,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_separates_region_boundaries_preserving_trailing_and_leading_comment_groups() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class A { } /* trailing
            exact */
            #region Types
            // Class documentation.
            class B { }
            #endregion
            class C { }↑
            """,
            """
            class A { } /* trailing
            exact */

            #region Types
            
            // Class documentation.
            class B { }
            
            #endregion

            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GlobalStatementSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_places_multiline_statement_gaps_on_both_sides_of_region_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓System.Console.WriteLine(1);
                #region Work
                if (true)
                {
                    System.Console.WriteLine(2);
                }
                #endregion
                System.Console.WriteLine(3);↑
                """,
                """
                System.Console.WriteLine(1);

                #region Work
                
                if (true)
                {
                    System.Console.WriteLine(2);
                }
                
                #endregion

                System.Console.WriteLine(3);
                """
            );
}

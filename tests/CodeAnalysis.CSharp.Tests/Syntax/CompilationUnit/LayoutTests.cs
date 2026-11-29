using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CompilationUnit;

public partial class LayoutTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_child_expansion_reconciles_root_spacing_without_broadening_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓namespace N { struct A { } }↑
                struct B { }
                """,
                """
                namespace N
                {
                    struct A { }
                }

                struct B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_preserves_multiple_blank_lines_at_all_root_sections_and_file_edges()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(
                typeof(StructuralHonestyAnalyzer).Assembly.Location,
                MetadataReferenceProperties.Assembly.WithAliases(["First", "Second"])
            )
        );

        return test.VerifyAsync(
            """


                ↓extern alias First;


                extern alias Second;


                using System;


                using System.Collections.Generic;


                [assembly: System.CLSCompliant(true)]


                class A { }


                class B { }


            ↑
            """,
            """


            extern alias First;


            extern alias Second;


            using System;


            using System.Collections.Generic;


            [assembly: System.CLSCompliant(true)]


            class A { }


            class B { }



            """
        );
    }

    // Require line breaks within root groups and blank lines between groups.
    // Require blank lines around classes and multiline statements; using directives do not trigger them.
    // Preserve existing larger gaps.
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_all_root_child_groups_from_single_line()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First", "Second"])
        );

        return test.VerifyAsync(
            """
                ↓extern alias First; extern alias Second; using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp; using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp; [assembly: System.CLSCompliant(true)] [module: System.Security.UnverifiableCode] class A { } class B { }↑
            """,
            """
            extern alias First;
            extern alias Second;

            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

            [assembly: System.CLSCompliant(true)]
            [module: System.Security.UnverifiableCode]

            class A { }

            class B { }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_adds_section_and_class_gaps_without_separating_multiline_usings()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First", "Second"])
        );

        return test.VerifyAsync(
            """
            ↓extern alias First;
            extern alias Second;
            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace =
                Second::AndreiShenets.CodeAnalysis.CSharp;
            using ThirdNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;
            [assembly: System.CLSCompliant(true)]
            [module: System.Security.UnverifiableCode]
            class A { }
            class B
            {
            }
            class C { }↑
            """,
            """
            extern alias First;
            extern alias Second;

            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace =
                Second::AndreiShenets.CodeAnalysis.CSharp;
            using ThirdNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

            [assembly: System.CLSCompliant(true)]
            [module: System.Security.UnverifiableCode]

            class A { }

            class B
            {
            }

            class C { }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Directive
    )]
    public Task Fix_after_pragma_restore_leaves_suppressed_region_and_its_boundaries()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            #pragma warning disable ASCA0001
            class A { }
            #pragma warning restore ASCA0001
            ↓class B{} class C{}↑
            """,
            """
            #pragma warning disable ASCA0001
            class A { }
            #pragma warning restore ASCA0001
            class B { }

            class C { }
            """
        );
    }
}

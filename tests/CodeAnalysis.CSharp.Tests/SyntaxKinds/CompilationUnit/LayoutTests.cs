using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.CompilationUnit;

public partial class LayoutTests
{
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
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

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
    // Within members, require blank lines around multiline entries; preserve existing larger gaps.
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
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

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
    public Task Fix_adds_missing_blank_lines_between_root_groups_and_around_multiline_members()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First", "Second"])
        );

        return test.VerifyAsync(
            """
            ↓extern alias First;
            extern alias Second;
            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;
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
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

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
}

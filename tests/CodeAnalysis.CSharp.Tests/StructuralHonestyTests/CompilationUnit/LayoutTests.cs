using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

public partial class LayoutTests
{
    // Require line breaks within extern/using/attribute groups and blank lines between groups and members;
    // preserve existing larger gaps.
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
    public Task Fix_adds_missing_blank_lines_between_root_groups_and_members_on_separate_lines()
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
            class B { }↑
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
}

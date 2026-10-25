using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GlobalStatement;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(LocalFunctionStatementSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public async Task Regular_local_function_keeps_attributes_and_modifiers_on_the_statement()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                [System.Obsolete] static void Local() { }
                Local();
                """
            );

        GlobalStatementSyntax wrapper = (GlobalStatementSyntax)root.Members[0];
        LocalFunctionStatementSyntax function = (LocalFunctionStatementSyntax)wrapper.Statement;

        await Assert.That(root.ContainsDiagnostics).IsFalse();
        await Assert.That(wrapper.AttributeLists.Count).IsEqualTo(0);
        await Assert.That(wrapper.Modifiers.Count).IsEqualTo(0);
        await Assert.That(function.AttributeLists.Count).IsEqualTo(1);
        await Assert.That(function.Modifiers[0].Kind()).IsEqualTo(SyntaxKind.StaticKeyword);
        await Assert.That(wrapper.ToFullString()).IsEqualTo(function.ToFullString());
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public async Task Script_fields_and_methods_are_direct_members_but_block_locals_remain_statements()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                int field = 1;
                int Read() => field;
                { int local = Read(); System.Console.WriteLine(local); }
                """,
                options: new CSharpParseOptions(kind: SourceCodeKind.Script)
            );

        GlobalStatementSyntax wrapper = (GlobalStatementSyntax)root.Members[2];
        BlockSyntax block = (BlockSyntax)wrapper.Statement;

        await Assert.That(root.ContainsDiagnostics).IsFalse();
        await Assert.That(root.Members.Count).IsEqualTo(3);
        await Assert.That(root.Members[0].Kind()).IsEqualTo(SyntaxKind.FieldDeclaration);
        await Assert.That(root.Members[1].Kind()).IsEqualTo(SyntaxKind.MethodDeclaration);
        await Assert.That(block.Statements[0].Kind()).IsEqualTo(SyntaxKind.LocalDeclarationStatement);
        await Assert.That(wrapper.AttributeLists.Count).IsEqualTo(0);
        await Assert.That(wrapper.Modifiers.Count).IsEqualTo(0);
        await Assert.That(wrapper.ToFullString()).IsEqualTo(block.ToFullString());
    }

    [Test]
    [TestArea(
        typeof(LocalFunctionStatementSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_regular_attributed_local_function_composes_root_attribute_and_body_owners() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                    ↓[System.Obsolete] static void Local() { return; } Local();↑
                """,
                """
                [System.Obsolete]
                static void Local() {
                    return;
                }
                Local();
                """
            );

    [Test]
    [TestArea(
        typeof(ExpressionStatementSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below
    )]
    public Task No_diagnostic_for_valid_final_script_expression_without_semicolon() =>
        CreateScriptAnalyzerTest()
            .VerifyAsync(
                """
                1 + 2
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_final_script_expression_formats_list_without_inserting_semicolon() =>
        CreateScriptFixTest()
            .VerifyAsync(
                """
                    ↓System.Math.Max(
                1, 2)↑
                """,
                """
                System.Math.Max(
                    1,
                    2
                )
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_script_block_locals_stay_statement_owned_beside_direct_field_and_method_members() =>
        CreateScriptFixTest()
            .VerifyAsync(
                """
                    ↓int field = 1; int Read() => field; {
                int local = Read(); System.Console.WriteLine(local);
                }↑
                """,
                """
                int field = 1;
                int Read() => field;
                {
                    int local = Read();
                    System.Console.WriteLine(local);
                }
                """
            );

    private static CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> CreateScriptAnalyzerTest()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest();

        test.SolutionTransforms.Add(UseScriptDocuments);

        return test;
    }

    private static CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> CreateScriptFixTest()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithFixIterations();

        test.SolutionTransforms.Add(UseScriptDocuments);

        return test;
    }

    private static Solution UseScriptDocuments(Solution solution, ProjectId projectId)
    {
        foreach (DocumentId documentId in solution.GetProject(projectId)!.DocumentIds)
        {
            solution = solution.WithDocumentSourceCodeKind(documentId, SourceCodeKind.Script);
        }

        return solution;
    }
}

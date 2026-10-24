using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

// Active real formatter cases prevent the production discovery gate passing on an all-skipped suite.
public sealed class IntegrationTests
{
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 24,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_at_configured_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        : base("123456")
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 23,
        Items = ItemCount.Single
    )]
    public Task Fix_above_configured_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(23)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C : System.Exception
                {
                    C()
                        : base("123456")
                    { }
                }↑
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                            "123456"
                        )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.Diagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 23,
        Items = ItemCount.Single
    )]
    public Task Diagnostic_without_a_code_fix() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                ↓class C : System.Exception
                {
                    C()
                        : base("123456")
                    { }
                }↑
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_when_static_fixer_verification_preserves_source() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C : System.Exception
            {
                C()
                    : base("123456")
                { }
            }
            """,
            """
            class C : System.Exception
            {
                C()
                    : base("123456")
                { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_with_static_analyzer_verification() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C : System.Exception
            {
                C()
                    : base("123456")
                { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 80
    )]
    public Task No_diagnostic_with_direct_RunAsync_and_a_named_source()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(80);

        test.TestState.Sources.Add(
            (
                "Named.cs",
                """
                class C { }
                """
            )
        );

        return test.RunAsync();
    }

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        EndOfLine = LineEnding.Lf
    )]
    public async Task Direct_operation_preserves_an_empty_argument_list()
    {
        ArgumentListSyntax node =
            CSharpSyntaxTree.ParseFirst<ArgumentListSyntax>(
                """
                class C
                {
                    void M()
                    {
                        M();
                    }
                }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, "lf");

        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        (ArgumentListSyntax result, bool changed) =
            node.Reformat(
                options,
                indentCount: 2,
                expandForWidth: false,
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        await Assert.That(result.ToFullString()).IsEqualTo("()");
        await Assert.That(changed).IsFalse();
    }
}

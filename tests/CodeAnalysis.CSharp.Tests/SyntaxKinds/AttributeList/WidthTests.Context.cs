using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class WidthTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task No_diagnostic_for_accessor_with_overlong_property_prefix() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                struct S
                {
                    int ExceptionallyLongPropertyName { [System.Obsolete] get => 0; }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 39,
        Trivia = TriviaKind.LineComment
    )]
    [Skip("Deferred until owning host top-down migration and shared UTF-16 coverage consolidation: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task No_diagnostic_for_utf16_suffix_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                [System.Serializable] class C { } // 😀
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 38,
        Trivia = TriviaKind.LineComment
    )]
    [Skip("Deferred until owning host top-down migration and shared UTF-16 coverage consolidation: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_utf16_suffix_counts_surrogate_pair_as_two_units() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓[System.Serializable] class C { } // 😀↑
                """,
                """
                [System.Serializable]
                class C { } // 😀
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_for_exhausted_later_line_inside_delegated_literal() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                [assembly:
                    System.Reflection.AssemblyTitle(@"first
                This deliberately overlong later literal line remains exactly as authored.
                last")
                ]
                """
            );
}

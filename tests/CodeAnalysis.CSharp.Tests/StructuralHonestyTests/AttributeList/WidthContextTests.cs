using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

public class WidthContextTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single,
        MaxLineLength = 40
    )]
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
        Items = ItemCount.Single,
        MaxLineLength = 39
    )]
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
        Items = ItemCount.Single,
        MaxLineLength = 38
    )]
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
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 40
    )]
    public Task No_diagnostic_for_exhausted_later_line_inside_delegated_literal() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                [
                    System.Obsolete(@"first
                This deliberately overlong later literal line remains exactly as authored.
                last")
                ]
                class C { }
                """
            );
}

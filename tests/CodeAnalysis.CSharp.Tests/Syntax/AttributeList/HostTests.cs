using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_enum_declaration_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                enum E { A }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                enum E { A }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        FinalNewline = FinalNewline.Absent
    )]
    public Task Fix_assembly_and_module_sequence_at_eof_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓[assembly: System.CLSCompliant(false)][module:
                System.Security.UnverifiableCode]↑
                """,
                """
                [assembly: System.CLSCompliant(false)]
                [module:
                    System.Security.UnverifiableCode
                ]
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_compilation_unit_sequence_with_following_member() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓using System;
                [assembly: CLSCompliant(false)]
                [module: System.Security.UnverifiableCode] class C { }↑
                """,
                """
                using System;

                [assembly: CLSCompliant(false)]
                [module: System.Security.UnverifiableCode]

                class C { }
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
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        FinalNewline = FinalNewline.Absent
    )]
    public Task No_diagnostic_for_short_assembly_and_module_sequence_at_eof() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.CLSCompliant(false)]
            [module: System.Security.UnverifiableCode]
            """
        );
}

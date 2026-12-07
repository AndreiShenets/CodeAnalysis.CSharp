using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_enum_declaration_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            FinalNewline = FinalNewline.Absent
        )
    ]
    public Task Fix_assembly_and_module_sequence_at_eof_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_compilation_unit_sequence_with_following_member() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            FinalNewline = FinalNewline.Absent
        )
    ]
    public Task No_diagnostic_for_short_assembly_and_module_sequence_at_eof() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.CLSCompliant(false)]
            [module: System.Security.UnverifiableCode]
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(MemberDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_declaration_threshold_separates_attributes_in_member_and_delegate_hosts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                class C
                {
                    ↓[Obsolete] public C(int value, int other) => Value = value + other;↑

                    public int Value { get; }

                    ↓[Obsolete] public int Count { get; set; } = 1234567890;↑

                    ↓[Obsolete] public static readonly int DefaultCapacity = 1234567;↑

                    ↓[Obsolete] public void Process(int value, int other) => Value.ToString();↑

                    void M()
                    {
                        ↓[Obsolete] static int LocalSum(int first, int second) => first + second;↑
                    }
                }

                ↓[Obsolete] delegate void LongDelegateName(object sender, EventArgs args);↑
                """,
                """
                using System;

                class C
                {
                    [Obsolete]
                    public C(int value, int other) => Value = value + other;

                    public int Value { get; }

                    [Obsolete]
                    public int Count { get; set; } = 1234567890;

                    [Obsolete]
                    public static readonly int DefaultCapacity = 1234567;

                    [Obsolete]
                    public void Process(int value, int other) => Value.ToString();

                    void M()
                    {
                        [Obsolete]
                        static int LocalSum(int first, int second) => first + second;
                    }
                }

                [Obsolete]
                delegate void LongDelegateName(object sender, EventArgs args);
                """
            );
}

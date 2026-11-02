using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BaseList;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_short_entries_chop_without_width_pressure_in_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface A { }
                interface B { }
                interface D { }

                class C
                    ↓: A, B, D↑
                { }
                """,
                """
                interface A { }
                interface B { }
                interface D { }

                class C
                    : A,
                    B,
                    D
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_entries_in_struct_reconciles_declaration_owned_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface A { }
                interface B { }
                interface D { }
                struct S ↓: A, B, D↑ { }
                """,
                """
                interface A { }
                interface B { }
                interface D { }

                struct S
                    : A,
                    B,
                    D
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_both_record_kinds_chop_entries_preserving_primary_parameters_and_terminators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface A { }
                interface B { }
                interface D { }

                record class R(int Value)
                    ↓: A, B, D↑;

                record struct S(int Value)
                    ↓: A, B, D↑;
                """,
                """
                interface A { }
                interface B { }
                interface D { }

                record class R(int Value)
                    : A,
                    B,
                    D;

                record struct S(int Value)
                    : A,
                    B,
                    D;
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Underlying type joins leading colon only"
    )]
    public Task Fix_enum_single_integral_entry_joins_leading_but_not_trailing_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                enum E
                    ↓:

                byte↑
                { }

                enum F ↓:

                ulong↑
                { }
                """,
                """
                enum E
                    : byte
                { }

                enum F :
                    ulong
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Primary-base arguments remain delegated during entry movement"
    )]
    public Task Fix_primary_base_entry_movement_keeps_argument_interior_and_count_policy() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface A { }
                interface B { }

                class Parent(int x, int y, int z) { }

                class C()
                    ↓: Parent(1,  2, 3), A, B↑
                { }
                """,
                """
                interface A { }
                interface B { }

                class Parent(int x, int y, int z) { }

                class C()
                    : Parent(1,  2, 3),
                    A,
                    B
                { }
                """
            );
}

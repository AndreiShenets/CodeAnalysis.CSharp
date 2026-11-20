using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ScopedType;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ScopedTypeSyntax),
        typeof(LocalDeclarationStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_and_authored_scoped_breaks_one_level_beyond() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int f;

                void M()
                {
                    scoped  ref readonly int first = ref f;

                    scoped
                        ref readonly int second = ref f;

                    scoped
                        System.Span<int> span = default;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ScopedTypeSyntax),
        typeof(LocalDeclarationStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_scoped_break_keeps_type_one_level_beyond_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int f;

                void M()
                {
                    ↓scoped

                    ref readonly int↑ alias = ref f;
                }
            }
            """,
            """
            class C
            {
                int f;

                void M()
                {
                    scoped
                        ref readonly int alias = ref f;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ScopedTypeSyntax),
        typeof(LocalDeclarationStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_multiline_type_starts_its_own_line_after_scoped() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓scoped System.Span<
                            int
                        >↑ span = default;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    scoped
                        System.Span<
                            int
                        > span = default;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ScopedTypeSyntax),
        typeof(LocalDeclarationStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_type_joining_its_own_break_stays_after_scoped() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    scoped ↓System
                        .Span<int>↑ span = default;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    scoped System.Span<int> span = default;
                }
            }
            """
        );
}

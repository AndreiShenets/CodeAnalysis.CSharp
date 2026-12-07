using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LocalDeclarationStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_prefixes_and_terminators() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream s)
                {
                    const int A = 1;

                    using System.IO.Stream u = s;
                    await using System.IO.Stream t = s;

                    int x = A;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_prefixes_declarations_and_terminators_use_statement_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream s)
                {
                    ↓const

                          int A = 1;↑

                    ↓await
              using

                            System.IO.Stream t = s;↑

                    ↓int x = A
                            ;↑
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream s)
                {
                    const
                        int A = 1;

                    await
                        using
                        System.IO.Stream t = s;

                    int x = A
                    ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_modifiers_declarations_and_terminators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Resource : System.IO.MemoryStream { }

            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream stream)
                {
                    const int x = 1;

                    await using System.IO.Stream first = stream;
                    ↓using@Resource second = new();↑
                }
            }
            """,
            """
            class Resource : System.IO.MemoryStream { }

            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream stream)
                {
                    const int x = 1;

                    await using System.IO.Stream first = stream;
                    using @Resource second = new();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_modifiers_declarations_and_terminators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Resource : System.IO.MemoryStream { }

            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream stream)
                {
                    ↓const  int x = 1	;↑

                    ↓await  using	System.IO.Stream first = stream  ;↑
                    ↓using  @Resource second = new()  ;↑
                }
            }
            """,
            """
            class Resource : System.IO.MemoryStream { }

            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream stream)
                {
                    const int x = 1;

                    await using System.IO.Stream first = stream;
                    using @Resource second = new();
                }
            }
            """
        );
}

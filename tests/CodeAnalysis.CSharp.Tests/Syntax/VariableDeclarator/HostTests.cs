using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.VariableDeclarator;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_local_initializer_uses_nested_statement_baseline_after_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    int ↓value // initial value

                = 1↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    int value // initial value
                        = 1;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute = "Inline declarator continues a separated declaration line"
        )
    ]
    public Task Fix_value_after_separated_field_declaration_continues_declaration_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public
                    int Value ↓=
                    1↑;
            }
            """,
            """
            class C
            {
                public
                    int Value =
                        1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(UsingStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute = "Inline declarator continues a separated header declaration line"
        )
    ]
    public Task Fix_value_after_separated_using_header_declaration_continues_declaration_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    using (
                        System.IDisposable d ↓=
                        null↑
                    )
                        return;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    using (
                        System.IDisposable d =
                            null
                    )
                        return;
                }
            }
            """
        );
}

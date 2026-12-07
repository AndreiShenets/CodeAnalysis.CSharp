using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DelegateDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_nested_continued_name_rebases_section_but_not_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N
                {
                    class C
                    {
                        ↓public delegate void
                  D<T, U>() where T : class where U : class

                                  ;↑
                    }
                }
                """,
                """
                namespace N
                {
                    class C
                    {
                        public delegate void
                            D<T, U>()
                                where T : class
                                where U : class
                        ;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_file_scoped_namespace_delegate_preserves_tuple_return_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N;

                ↓delegate
                 (int first, int second)
                  D();↑
                """,
                """
                namespace N;

                delegate
                    (int first, int second)
                    D();
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_nested_ref_readonly_return_and_empty_parameter_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct Container
            {
                public delegate
                    ref readonly int
                    D();
            }
            """
        );
}

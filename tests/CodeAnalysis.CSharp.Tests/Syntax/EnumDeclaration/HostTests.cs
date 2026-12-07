using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EnumDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_separate_attributes_excluded_from_header_shape_and_local_length() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Flags]
            public enum LongNameEnum { A, B, C }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_nested_enum_uses_containing_type_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N
                {
                    class C
                    {
                        ↓protected internal enum E
                {
                A = 1,
                B
                }↑
                    }
                }
                """,
                """
                namespace N
                {
                    class C
                    {
                        protected internal enum E
                        {
                            A = 1,
                            B
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_file_local_enum_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N;

                ↓file enum E
                    { A }↑
                """,
                """
                namespace N;

                file enum E
                {
                    A
                }
                """
            );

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
            Items = ItemCount.Single
        )
    ]
    public Task Fix_expanded_enum_splits_attribute_exterior_without_expanding_attribute_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Flags] enum E
                {
                    A,
                    B
                }↑
                """,
                """
                [System.Flags]
                enum E
                {
                    A,
                    B
                }
                """
            );
}

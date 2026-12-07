using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExternAliasDirective;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ExternAliasDirectiveSyntax),
            typeof(NamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_nested_namespace_placement_precedes_extern_continuations()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference.CreateFromFile(
                    typeof(StructuralHonestyAnalyzer).Assembly.Location,
                    MetadataReferenceProperties.Assembly.WithAliases(["Library"])
                )
            );

        return test.VerifyAsync(
            """
            namespace Outer
            {
                ↓namespace Inner { extern
            alias
            Library
            ; }↑
            }
            """,
            """
            namespace Outer
            {
                namespace Inner
                {
                    extern
                        alias
                        Library;
                }
            }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(ExternAliasDirectiveSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_file_scoped_namespace_guarded_semicolon_returns_to_unindented_directive_baseline()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference.CreateFromFile(
                    typeof(StructuralHonestyAnalyzer).Assembly.Location,
                    MetadataReferenceProperties.Assembly.WithAliases(["Library"])
                )
            );

        return test.VerifyAsync(
            """
            namespace Example;

            ↓extern
                        alias
                            Library

                        /* terminator */ ;↑
            """,
            """
            namespace Example;

            extern
                alias
                Library
            /* terminator */
            ;
            """
        );
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AliasQualifiedName;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AliasQualifiedNameSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_using_alias_targets_join_separator_boundaries()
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
            extern alias Library;

            using Text = ↓global::
                System↑.String;
            using Analyzers = ↓Library
                ::AndreiShenets↑.CodeAnalysis;
            """,
            """
            extern alias Library;

            using Text = global::System.String;
            using Analyzers = Library::AndreiShenets.CodeAnalysis;
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(AliasQualifiedNameSyntax),
            typeof(MemberAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_access_receiver_joins_separator_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓global
                        ::System↑.Console.WriteLine();
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    global::System.Console.WriteLine();
                }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QualifiedName;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_using_targets_join_dot_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using ↓System
                .Collections↑;
            using Text = ↓System.
                String↑;
            """,
            """
            using System.Collections;
            using Text = System.String;
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_namespace_name_joins_dot_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            namespace ↓Example
                .Services↑;
            """,
            """
            namespace Example.Services;
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(ExplicitInterfaceSpecifierSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_explicit_interface_name_joins_without_owning_the_terminal_dot() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C : System.IEquatable<int>
            {
                bool ↓System
                    .IEquatable<int>↑.Equals(int other) => true;
            }
            """,
            """
            class C : System.IEquatable<int>
            {
                bool System.IEquatable<int>.Equals(int other) => true;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(ObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_created_type_joins_only_the_separated_nested_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object M()
                {
                    return new ↓System
                        .Text↑.StringBuilder();
                }
            }
            """,
            """
            class C
            {
                object M()
                {
                    return new System.Text.StringBuilder();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(AttributeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_attribute_name_joins_dot_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            [assembly:
                ↓System.

             Reflection↑.AssemblyTitle("")
            ]
            """,
            """
            [assembly:
                System.Reflection.AssemblyTitle("")
            ]
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(TypeConstraintSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_constraint_qualified_name_continuation_uses_constraint_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T>
                where T
                    : ↓System.Collections // namespace
                                .IEnumerable↑
            { }
            """,
            """
            class C<T>
                where T
                    : System.Collections // namespace
                        .IEnumerable
            { }
            """
        );
}

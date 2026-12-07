using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExplicitInterfaceSpecifier;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_property_specifier_dot_preserves_host_established_following_identifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    int P { get; }
                }

                class C : I
                {
                    int
                        ↓I
                .↑
                            P => 0;
                }
                """,
                """
                interface I
                {
                    int P { get; }
                }

                class C : I
                {
                    int
                        I
                            .
                            P => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_indexer_specifier_dot_preserves_host_established_this_and_bracket_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    int this[int index] { get; }
                }

                class C : I
                {
                    int
                        ↓I
                .↑
                            this[int index] => 0;
                }
                """,
                """
                interface I
                {
                    int this[int index] { get; }
                }

                class C : I
                {
                    int
                        I
                            .
                            this[int index] => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(EventDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_event_specifier_dot_preserves_host_established_identifier_and_accessors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    event System.Action E;
                }

                class C : I
                {
                    event System.Action
                        ↓I
                .↑
                            E
                    {
                        add { }
                        remove { }
                    }
                }
                """,
                """
                interface I
                {
                    event System.Action E;
                }

                class C : I
                {
                    event System.Action
                        I
                            .
                            E
                    {
                        add { }
                        remove { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_operator_specifier_dot_preserves_host_established_operator_and_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I<T> where T : I<T>
                {
                    static abstract T operator -(T value);
                }

                class C : I<C>
                {
                    static C
                        ↓I<C>
                .↑
                            operator -(C value) => value;
                }
                """,
                """
                interface I<T> where T : I<T>
                {
                    static abstract T operator -(T value);
                }

                class C : I<C>
                {
                    static C
                        I<C>
                            .
                            operator -(C value) => value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_conversion_specifier_dot_preserves_host_established_operator_and_target_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I<T> where T : I<T>
                {
                    static abstract implicit operator int(T value);
                }

                class C : I<C>
                {
                    static implicit
                        ↓I<C>
                .↑
                            operator int(C value) => 0;
                }
                """,
                """
                interface I<T> where T : I<T>
                {
                    static abstract implicit operator int(T value);
                }

                class C : I<C>
                {
                    static implicit
                        I<C>
                            .
                            operator int(C value) => 0;
                }
                """
            );
}

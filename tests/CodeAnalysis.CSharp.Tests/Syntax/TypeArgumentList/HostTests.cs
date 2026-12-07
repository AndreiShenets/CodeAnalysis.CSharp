using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeArgumentList;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_using_alias_target_list_chops_at_target_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using Items =
                System.Collections.Generic.Dictionary↓<
            int,
            string>↑;
            """,
            """
            using Items =
                System.Collections.Generic.Dictionary<
                    int,
                    string
                >;
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 32,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_using_alias_target_list_chops_after_target_moves_for_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓global using Items = System.Collections.Generic.Dictionary<string, int>;↑
                """,
                """
                global using Items =
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(BaseListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_base_type_list_uses_introduced_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
                : System.Collections.Generic.Dictionary↓<int,
            string>↑
            { }
            """,
            """
            class C
                : System.Collections.Generic.Dictionary<
                    int,
                    string
                >
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Documentation
        )
    ]
    public Task No_diagnostic_for_generic_names_inside_documentation_crefs() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /// <summary>
            /// See <see cref="System.Collections.Generic.Dictionary
            ///     {TKey,
            /// TValue}"/>.
            /// </summary>
            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_constraint_type_list_chops_at_moved_constraint_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T>
                ↓where T : System.Collections.Generic.IDictionary<int,
            long>↑
            { }
            """,
            """
            class C<T>
                where T
                    : System.Collections.Generic.IDictionary<
                        int,
                        long
                    >
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(AttributeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_generic_attribute_list_chops_at_expanded_attribute_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class AAttribute<T> : System.Attribute { }

            ↓[A<int
            >]↑
            class C { }
            """,
            """
            class AAttribute<T> : System.Attribute { }

            [
                A<
                    int
                >
            ]
            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(PrimaryConstructorBaseTypeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 59,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_primary_base_value_argument_chop_suffices_and_type_arguments_stay_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(59)
            .VerifyAsync(
                """
                class C()
                    : System.Collections.Generic.Dictionary<int, string>↓(10)↑
                { }
                """,
                """
                class C()
                    : System.Collections.Generic.Dictionary<int, string>(
                        10
                    )
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(PrimaryConstructorBaseTypeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 50,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_primary_base_type_arguments_chop_after_insufficient_value_argument_chop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C()
                    : System.Collections.Generic.Dictionary↓<int, string>↑↓(10)↑
                { }
                """,
                """
                class C()
                    : System.Collections.Generic.Dictionary<
                        int,
                        string
                    >(
                        10
                    )
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_unbound_nameof_omitted_interior_collapses_and_keeps_arguments_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                string name =
                    nameof(List↓<
                    >↑);
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                string name =
                    nameof(List<>);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(ExtensionMemberCrefSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Documentation
        )
    ]
    public Task No_diagnostic_for_extension_member_cref_type_arguments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /// <summary>
            /// See <see cref="E.extension
            ///     {T}(T).M"/>.
            /// </summary>
            static class E
            {
                extension<T>(T value)
                {
                    public void M() { }
                }
            }
            """
        );
}

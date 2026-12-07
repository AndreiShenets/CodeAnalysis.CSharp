using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterList;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute =
                "Attached type-parameter list follows identifier separated below an already continued specifier"
        )
    ]
    public Task Fix_continued_explicit_interface_method_list_inherits_identifier_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    void M<T, U>();
                }

                class C : I
                {
                    void
                        I.
                            M↓<T,
                U>↑()
                    { }
                }
                """,
                """
                interface I
                {
                    void M<T, U>();
                }

                class C : I
                {
                    void
                        I.
                            M<
                                T,
                                U
                            >()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute =
                "Continued delegate name supplies the list baseline after a preformatted multiline return type"
        )
    ]
    public Task Fix_list_after_multiline_return_type_uses_continued_delegate_name_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                delegate
                    System.Collections.Generic.Dictionary<
                        int,
                        string
                    >
                    D↓<T,
                U>↑();
                """,
                """
                delegate
                    System.Collections.Generic.Dictionary<
                        int,
                        string
                    >
                    D<
                        T,
                        U
                    >();
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Attached, continued-name and detached-opener structural baselines"
        )
    ]
    public Task Fix_attached_and_detached_openers_use_structural_not_authored_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class Outer
                {
                    class Attached↓<T,
                U>↑
                    { }

                    class
                        Continued↓<T,
                U>↑
                    { }

                    class
                        Detached // type parameters
                        ↓<T,
                U>↑
                    { }
                }
                """,
                """
                class Outer
                {
                    class Attached<
                        T,
                        U
                    >
                    { }

                    class
                        Continued<
                            T,
                            U
                        >
                    { }

                    class
                        Detached // type parameters
                        <
                            T,
                            U
                        >
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Delimiter-span normalization independent of struct header placement"
        )
    ]
    public Task Fix_struct_list_normalizes_owned_delimiter_span() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                struct S↓<T,
                U>↑
                { }
                """,
                """
                struct S<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Delimiter-span normalization preserves variance interiors"
        )
    ]
    public Task Fix_variant_interface_chops_entries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I↓<in T,
                out U>↑
                { }
                """,
                """
                interface I<
                    in T,
                    out U
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute =
                "Delimiter-span normalization for implicit/explicit record classes and record structs"
        )
    ]
    public Task Fix_both_record_kinds_and_record_class_spellings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                record R↓<T,
                U>↑;

                record class RC↓<T,
                U>↑;

                record struct RS↓<T,
                U>↑;
                """,
                """
                record R<
                    T,
                    U
                >;

                record class RC<
                    T,
                    U
                >;

                record struct RS<
                    T,
                    U
                >;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Successive header breaks retain one flat opener baseline"
        )
    ]
    public Task Fix_delegate_successive_header_breaks_do_not_accumulate_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                public
                    delegate
                    void
                    D // type parameters
                    ↓<in T,
                out U>↑();
                """,
                """
                public
                    delegate
                    void
                    D // type parameters
                    <
                        in T,
                        out U
                    >();
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_method_with_parent_established_continued_name_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    public static void
                        M↓<T,
                U>↑()
                    { }
                }
                """,
                """
                class C
                {
                    public static void
                        M<
                            T,
                            U
                        >()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Bodyless interface method dispatch"
        )
    ]
    public Task Fix_semicolon_only_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    void M↓<T,
                U>↑();
                }
                """,
                """
                interface I
                {
                    void M<
                        T,
                        U
                    >();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_local_function_with_parent_established_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        void Local↓<T,
                U>↑()
                        { }
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<
                            T,
                            U
                        >()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_extension_block_keyword_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension↓<T,
                U>↑(System.Collections.Generic.KeyValuePair<T, U> value)
                    { }
                }
                """,
                """
                static class Extensions
                {
                    extension<
                        T,
                        U
                    >(System.Collections.Generic.KeyValuePair<T, U> value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Documentation | TriviaKind.BlockComment
        )
    ]
    public Task Fix_preserves_parent_owned_exteriors_documentation_and_sibling_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                /// <summary>Preserved documentation.</summary>
                class C /* name */  ↓<T,
                U>↑  /* exterior */
                    where T : class
                { }


                class Sibling { }
                """,
                """
                /// <summary>Preserved documentation.</summary>
                class C /* name */  <
                    T,
                    U
                >  /* exterior */
                    where T : class
                { }


                class Sibling { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute =
                "Attached opener inherits separately continued explicit-interface identifier, not qualifier baseline"
        )
    ]
    public Task Fix_explicit_interface_method_list_inherits_identifier_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    void M<T, U>();
                }

                class C : I
                {
                    void I.
                        M↓<T,
                U>↑()
                    { }
                }
                """,
                """
                interface I
                {
                    void M<T, U>();
                }

                class C : I
                {
                    void I.
                        M<
                            T,
                            U
                        >()
                    { }
                }
                """
            );
}

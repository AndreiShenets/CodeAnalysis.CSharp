using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_class_body_splits_whole_sequence_without_moving_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.Serializable] class C
                {
                    int field;
                }↑
                """,
                """
                [System.Obsolete]
                [System.Serializable]
                class C
                {
                    int field;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_enum_body_separates_attribute_without_reformatting_members() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] enum E {
                  First, Second
                      }↑
                """,
                """
                [System.Obsolete]
                enum E {
                  First, Second
                      }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_record_body_separates_attribute_and_preserves_compact_neighbor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] record R
                {
                    int P { get; init; }
                }
                [System.Obsolete] record Compact;↑
                """,
                """
                [System.Obsolete]
                record R
                {
                    int P { get; init; }
                }

                [System.Obsolete] record Compact;
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_delegate_parameter_list_splits_attribute_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] delegate void D(int
                    value);↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                delegate void D(
                    int
                    value
                );
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal | TriviaKind.BlockComment
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_field_initializer_literal_splits_sequence_preserving_contents() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] /* compatibility */ [System.NonSerialized] string value = @"first

                  last";
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete] /* compatibility */
                    [System.NonSerialized]
                    string value = @"first

                  last";
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_host_comment_splits_sequence_preserving_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.NonSerialized] int /* explanation
                  exact */ value;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.NonSerialized]
                    int /* explanation
                  exact */ value;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EventFieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_event_field_initializer_separates_attribute() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] event System.Action E = () =>
                        { };
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    event System.Action E = () =>
                        { };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(BasePropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_property_and_indexer_headers_preserve_unowned_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public
                  int P => 0;
                    [System.Obsolete] public
                  int this[int i] => i;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public
                  int P => 0;
                    [System.Obsolete]
                    public
                  int this[int i] => i;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EventDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_event_and_accessor_split_their_own_sequences() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] event System.Action E
                    {
                        [System.Diagnostics.DebuggerStepThrough] add
                        { }
                        [System.Diagnostics.DebuggerStepThrough] remove { }
                    }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    event System.Action E
                    {
                        [System.Diagnostics.DebuggerStepThrough]
                        add
                        { }
                        [System.Diagnostics.DebuggerStepThrough] remove { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EnumMemberDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_enum_member_initializer_separates_attribute_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E
                {
                    [System.Obsolete] A = 1
                      + 2,
                    [System.Obsolete] B = 4
                }↑
                """,
                """
                enum E
                {
                    [System.Obsolete]
                    A = 1
                      + 2,
                    [System.Obsolete] B = 4
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(BaseMethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_destructor_operator_and_conversion_separate_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] ~C()
                    { }
                    [System.Obsolete] public static C operator +(C x, C y)
                        => x;
                    [System.Obsolete] public static explicit operator int(C x)
                        => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    ~C()
                    { }
                    [System.Obsolete]
                    public static C operator +(C x, C y)
                        => x;
                    [System.Obsolete]
                    public static explicit operator int(C x)
                        => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParameterSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_parameter_default_literal_reconciles_list_and_attribute_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M([System.Runtime.InteropServices.In] string value = @"first
                  last") { }
                }↑
                """,
                """
                class C
                {
                    void M(
                        [System.Runtime.InteropServices.In]
                        string value = @"first
                  last"
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(TypeParameterSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_variant_type_parameter_separates_attributes_without_rewriting_variance() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<[A] out
                  T> { }
                class AAttribute : System.Attribute { }↑
                """,
                """
                interface I<
                    [A]
                    out
                  T
                > { }

                class AAttribute : System.Attribute { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_multiline_lambda_body_splits_sequence_preserving_first_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Func<int> f = [System.Obsolete][System.Diagnostics.DebuggerStepThrough] () =>
                    {
                        return 0;
                    };
                }↑
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    [System.Diagnostics.DebuggerStepThrough]
                    () =>
                    {
                        return 0;
                    };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_child_block_expansion_makes_attributed_lambda_and_field_multiline_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] System.Func<int> f = [System.Obsolete] () => { return 0; };
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f = [System.Obsolete]
                    () => {
                        return 0;
                    };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(TypeParameterSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task No_diagnostic_for_compact_attributed_entries_and_lambda_in_multiline_containers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M([System.Runtime.InteropServices.In] int value) { }
                System.Func<int> f = [System.Obsolete] () => 0;
            }

            interface I<[A] out T> { }

            class AAttribute : System.Attribute { }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Root attribute sequence stays separated from following multiline member"
    )]
    public Task No_diagnostic_for_separated_compilation_unit_attributes_before_multiline_member() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            [assembly: CLSCompliant(false)]
            [module: System.Security.UnverifiableCode]

            class C
            {
                int field;
            }

            class Neighbor
            {
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task No_diagnostic_for_multiline_trailing_comment_outside_compact_host() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete] struct S { } /* outside
              exact */
            """
        );
}

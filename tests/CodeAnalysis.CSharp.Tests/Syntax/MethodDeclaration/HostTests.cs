using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MethodDeclaration;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_parameter_normalization_reconciles_attributes_constraint_section_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] int M<T>(
                 int first,
                  int second) where T : class => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    int M<T>(
                        int first,
                        int second
                    )
                        where T : class
                        => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_nonempty_block_placement_and_independently_owned_expansion_separate_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M() { return; }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    [Skip(
        "Local-function list-width composition belongs to #132/#265, not clause interiors: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132"
    )]
    public Task Fix_nested_local_function_retains_independent_list_width_decision() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                ↓class C
                {
                    void Outer<T>() where T : class
                    {
                        void Local<TFirstParameterName, TSecondParameterName>() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void Outer<T>() where T : class
                    {
                        void Local<
                            TFirstParameterName,
                            TSecondParameterName
                        >() { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Clause-owner diagnostics compose across block, expression and bodyless method forms without unrelated hosts"
    )]
    public Task Fix_clause_owner_normalization_composes_across_method_body_and_terminator_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                abstract class Methods
                {
                    public abstract void Abstract<T>()
                        ↓where T : class,
                new()↑;

                    public static extern void Extern<T>()
                        ↓where T : class,
                new()↑;

                    void Block<T>()
                        ↓where T : class,
                new()↑
                    { }

                    T Expression<T>()
                        ↓where T : class,
                new()↑
                        => new T();
                }

                interface I
                {
                    void M<T>()
                        ↓where T : class,
                new()↑;
                }

                partial class Partial
                {
                    partial void M<T>()
                        ↓where T : class,
                new()↑;
                }
                """,
                """
                abstract class Methods
                {
                    public abstract void Abstract<T>()
                        where T
                            : class,
                            new();

                    public static extern void Extern<T>()
                        where T
                            : class,
                            new();

                    void Block<T>()
                        where T
                            : class,
                            new()
                    { }

                    T Expression<T>()
                        where T
                            : class,
                            new()
                        => new T();
                }

                interface I
                {
                    void M<T>()
                        where T
                            : class,
                            new();
                }

                partial class Partial
                {
                    partial void M<T>()
                        where T
                            : class,
                            new();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_actual_lambda_block_expansion_reconciles_attributes_and_expression_start_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] System.Action M() => () => { return; };↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Action M() =>
                        () => {
                            return;
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_return_type_moves_expression_without_reindenting_opaque_type_argument_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Collections.Generic.IEnumerable<
                        int> M() => null;↑
                }
                """,
                """
                class C
                {
                    System.Collections.Generic.IEnumerable<
                        int> M() =>
                        null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_constraint_comment_terminator_uses_first_header_baseline_not_continued_name_or_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class Outer
                {
                    interface I
                    {
                        ↓void
                            M<T>()
                                where T : class /* constraint
                 unchanged */;↑
                    }
                }
                """,
                """
                class Outer
                {
                    interface I
                    {
                        void
                            M<T>()
                                where T : class /* constraint
                 unchanged */
                        ;
                    }
                }
                """
            );

    [Test]
    [Skip(
        "Re-enable after type-parameter entry/attribute composition is supported by #335: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/335"
    )]
    public Task Fix_type_parameter_attribute_descendants_remain_reachable() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<[A(nameof(
                System.String))] T>() where T : class { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                class C
                {
                    void M<
                        [
                            A(nameof(
                                System.String
                            ))
                        ]
                        T
                    >()
                        where T : class
                    { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    [Skip(
        "Re-enable after parameter entry/attribute composition is supported by #32: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/32"
    )]
    public Task Fix_parameter_attribute_descendants_remain_reachable() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T>([A(nameof(
                System.String))] int value) where T : class { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                class C
                {
                    void M<T>(
                        [
                            A(nameof(
                                System.String
                            ))
                        ]
                        int value
                    )
                        where T : class
                    { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_adjacent_declaration_placement_does_not_wrap_fitting_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T>() where T : class { } int exceptionallyLongAdjacentFieldName;
                }↑
                """,
                """
                class C
                {
                    void M<T>() where T : class { }
                    int exceptionallyLongAdjacentFieldName;
                }
                """
            );
}

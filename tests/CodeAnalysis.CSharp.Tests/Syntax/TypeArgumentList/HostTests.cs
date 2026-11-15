using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeArgumentList;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(TypeArgumentListSyntax),
        typeof(UsingDirectiveSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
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
    [TestArea(
        typeof(TypeArgumentListSyntax),
        typeof(UsingDirectiveSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 32,
        Items = ItemCount.Multiple
    )]
    public Task Fix_using_alias_target_list_chops_after_target_moves_for_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(TypeArgumentListSyntax),
        typeof(BaseListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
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
    [TestArea(
        typeof(TypeArgumentListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Documentation
    )]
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
}

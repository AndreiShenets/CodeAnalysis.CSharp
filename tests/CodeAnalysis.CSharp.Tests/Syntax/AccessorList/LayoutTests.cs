using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorList;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AccessorListSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_fitting_compact_lists_preserves_inline_spacing() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int ReadOnly {  get;  }
                public int Value { get;   init; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorListSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_authored_multiline_single_accessor_trims_brace_edges_and_uses_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{


            get;


                        }↑
            }
            """,
            """
            class C
            {
                public int P
                {
                    get;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorListSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_authored_multiline_list_chops_direct_accessors_without_inserting_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{ get; private set;
                }↑
            }
            """,
            """
            class C
            {
                public int P
                {
                    get;
                    private set;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorListSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_accessor_chops_list_without_rewriting_preformatted_arrow_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{ get => 0; set =>
                        System.GC.KeepAlive(value); }↑
            }
            """,
            """
            class C
            {
                public int P
                {
                    get => 0;
                    set =>
                        System.GC.KeepAlive(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorListSyntax),
        typeof(EventDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_accessor_starts_preserves_authored_grouping_and_preformatted_block_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public event System.Action E
                ↓{
            add
                    {
                        System.GC.KeepAlive(value);
                    }


                            remove { }
                }↑
            }
            """,
            """
            class C
            {
                public event System.Action E
                {
                    add
                    {
                        System.GC.KeepAlive(value);
                    }


                    remove { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorListSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_list_boundaries_keep_trailing_comments_and_indent_standalone_comments_inside_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{ // opener

            get; // getter
            // setter
            set;

            // closer
                        }↑
            }
            """,
            """
            class C
            {
                public int P
                { // opener
                    get; // getter
                    // setter
                    set;
                    // closer
                }
            }
            """
        );
}

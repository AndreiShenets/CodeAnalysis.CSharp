using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedParameterList;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_attached_list_tokens_uses_indexer_entries_and_closer_levels()
    {
        BracketedParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<BracketedParameterListSyntax>(
                """
                class C
                {
                    public int this[
                int first
                ,
                long second
                ] => 0;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters.GetSeparator(0)))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.CloseBracketToken))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_list_after_continued_specifier_uses_name_line_level()
    {
        BracketedParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<BracketedParameterListSyntax>(
                """
                class C : I
                {
                    public int
                        I.this[
                    int i
                    ] => i;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.CloseBracketToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_detached_guarded_opener_uses_header_continuation_level()
    {
        BracketedParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<BracketedParameterListSyntax>(
                """
                class C
                {
                    public int this // key
                        [
                    string key
                    ] => 0;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.CloseBracketToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_list_after_multiline_type_uses_closing_line_level()
    {
        IndexerDeclarationSyntax[] indexers =
            [
                .. CSharpSyntaxTree
                    .ParseText(
                        """
                        class C
                        {
                            public System.Collections.Generic.Dictionary<
                                string,
                                int
                            > this[
                        long key
                        ] => null;

                            public
                                System.Collections.Generic.Dictionary<
                                    string,
                                    int
                                > this[
                        short key
                        ] => null;
                        }
                        """
                    )
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<IndexerDeclarationSyntax>()
            ];

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(indexers[0].ParameterList))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(indexers[0].ParameterList.Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(indexers[0].ParameterList.CloseBracketToken))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(indexers[1].ParameterList))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(indexers[1].ParameterList.Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(indexers[1].ParameterList.CloseBracketToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_list_after_multiline_type_uses_continued_name_level()
    {
        BracketedParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<BracketedParameterListSyntax>(
                """
                class C
                {
                    public
                        System.Collections.Generic.Dictionary<
                            string,
                            int
                        >
                        this[
                short key
                ] => null;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.CloseBracketToken))
            .IsEqualTo(2u);
    }
}

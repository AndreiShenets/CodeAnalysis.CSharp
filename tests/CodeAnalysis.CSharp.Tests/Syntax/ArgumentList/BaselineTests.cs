using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class BaselineTests
{
    [Test]
    public async Task Creation_list_inherits_continued_type_start_not_generic_closing_line()
    {
        ArgumentListSyntax arguments =
            CSharpSyntaxTree.ParseFirst<ArgumentListSyntax>(
                """
                class C
                {
                    object value = new
                        System.Tuple<
                int, int>(
                1
                ,
                2
                );
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(arguments))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(arguments.OpenParenToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(arguments.Arguments[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(arguments.Arguments.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(arguments.CloseParenToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Detached_invocation_list_uses_host_continuation_and_list_relative_offsets()
    {
        ArgumentListSyntax arguments =
            CSharpSyntaxTree.ParseFirst<ArgumentListSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Math.Max
                            (
                1
                ,
                2
                );
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(arguments))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(arguments.OpenParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(arguments.Arguments[0]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(arguments.Arguments.GetSeparator(0)))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(arguments.CloseParenToken))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Initializer_list_entries_commas_and_closer_use_opener_offsets()
    {
        ArgumentListSyntax arguments =
            CSharpSyntaxTree.ParseFirst<ArgumentListSyntax>(
                """
                class C : System.Exception
                {
                    C()
                        : base(
                "message"
                ,
                null
                ) { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(arguments))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(arguments.OpenParenToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(arguments.Arguments[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(arguments.Arguments.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(arguments.Arguments[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(arguments.CloseParenToken))
            .IsEqualTo(2u);
    }
}

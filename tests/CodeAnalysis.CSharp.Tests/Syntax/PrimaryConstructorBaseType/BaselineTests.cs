using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrimaryConstructorBaseType;

public class BaselineTests
{
    [Test]
    public async Task Attached_arguments_inherit_entry_type_start_not_multiline_type_last_token()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B<T>(int first, int second) { }
                class Outer
                {
                    class
                        C(int value)
                            : B<
                int
                >(
                value
                ,
                value
                )
                    { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.CloseParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(
                baselines.GetBaseline(
                    entry.ArgumentList
                        .Arguments
                        .GetSeparator(0)
                )
            )
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.Arguments[0]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.Arguments[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.OpenParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(entry.ArgumentList)).IsEqualTo(3u);
        await Assert.That(baselines.GetBaseline(entry.Type)).IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(entry.Type.GetLastToken()))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(entry)).IsEqualTo(3u);
    }

    [Test]
    public async Task Protected_detached_arguments_use_ordinary_continuation_below_entry_type_start()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B(int first, int second) { }
                class Outer
                {
                    class
                        C(int value)
                            : B // arguments
                (
                value
                ,
                value
                )
                    { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(entry.Type)).IsEqualTo(3u);
        await Assert.That(baselines.GetBaseline(entry.ArgumentList)).IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.OpenParenToken))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.Arguments[0]))
            .IsEqualTo(5u);

        await Assert
            .That(
                baselines.GetBaseline(
                    entry.ArgumentList
                        .Arguments
                        .GetSeparator(0)
                )
            )
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.CloseParenToken))
            .IsEqualTo(4u);
    }

    [Test]
    public async Task Protected_detached_opener_ignores_multiline_type_closing_line()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                record B<T>(int Value);
                class Outer
                {
                    record
                        C(int Value) : B<
                int> // arguments
                (Value);
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(entry.ArgumentList)).IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.CloseParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(entry.Type)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(entry)).IsEqualTo(2u);
    }

    [Test]
    public async Task Inline_entry_and_attached_arguments_share_inline_colon_baseline()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B(int value) { }
                class Outer
                {
                    class C(int value) : B(
                value
                ) { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.Arguments[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.CloseParenToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(entry.ArgumentList)).IsEqualTo(1u);
        await Assert.That(baselines.GetBaseline(entry.Type)).IsEqualTo(1u);
    }

    [Test]
    public async Task Whitespace_detached_opener_reports_current_continuation_without_predicting_join()
    {
        PrimaryConstructorBaseTypeSyntax entry =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class B(int value) { }
                class Outer
                {
                    class C(int value)
                        : B
                (value)
                    { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(entry.ArgumentList)).IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(entry.ArgumentList.CloseParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(entry.Type)).IsEqualTo(2u);
    }
}

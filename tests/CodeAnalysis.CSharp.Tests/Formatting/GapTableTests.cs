using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

public class GapTableTests
{
    [Test]
    public async Task Line_queries_follow_gap_writes()
    {
        GapTable gaps = Create("int a\n= 1;");
        int equals = IndexOf(gaps, "=");
        int one = IndexOf(gaps, "1");

        bool before = gaps.OnSameLine(0, one);

        bool written =
            gaps.WriteGap(
                equals,
                default,
                SyntaxFactory.TriviaList(SyntaxFactory.Space)
            );

        bool after = gaps.OnSameLine(0, one);

        await Assert.That(before).IsFalse();
        await Assert.That(written).IsTrue();
        await Assert.That(after).IsTrue();
        await Assert.That(GetText(gaps)).IsEqualTo("int a = 1;");
    }

    [Test]
    public async Task Version_changes_only_with_real_edits()
    {
        GapTable gaps = Create("int a = 1;");
        int equals = IndexOf(gaps, "=");

        bool unchanged =
            gaps.WriteGap(
                equals,
                gaps.GetGapTrailing(equals),
                gaps.GetLeading(equals)
            );

        int versionAfterNoOp = gaps.Version;

        bool changed =
            gaps.WriteGap(
                equals,
                default,
                SyntaxFactory.TriviaList(SyntaxFactory.Space)
            );

        await Assert.That(unchanged).IsFalse();
        await Assert.That(versionAfterNoOp).IsEqualTo(0);
        await Assert.That(changed).IsTrue();
        await Assert.That(gaps.Version).IsEqualTo(1);
    }

    [Test]
    public async Task Frozen_gaps_ignore_writes()
    {
        GapTable gaps = Create("int a  =  1;");
        int equals = IndexOf(gaps, "=");
        bool[] frozenGaps = new bool[gaps.Count + 1];
        frozenGaps[equals] = true;
        gaps.MarkFrozen(frozenGaps, new bool[gaps.Count], []);

        bool written =
            gaps.WriteGap(
                equals,
                default,
                SyntaxFactory.TriviaList(SyntaxFactory.Space)
            );

        await Assert.That(written).IsFalse();

        await Assert.That(GetText(gaps))
            .IsEqualTo("int a  =  1;");
    }

    [Test]
    public async Task Bare_carriage_returns_break_lines()
    {
        GapTable gaps = Create("int a\r= 1;");

        await Assert.That(gaps.OnSameLine(0, IndexOf(gaps, "1")))
            .IsFalse();

        await Assert.That(gaps.SpansLines(0, IndexOf(gaps, "1")))
            .IsTrue();
    }

    [Test]
    public async Task Multiline_token_text_breaks_lines()
    {
        GapTable gaps = Create("string a = @\"x\ny\"; int b;");
        int literal = IndexOf(gaps, "@\"x\ny\"");

        await Assert.That(gaps.TokenHasBreak(literal)).IsTrue();

        await Assert.That(gaps.OnSameLine(0, IndexOf(gaps, "b")))
            .IsFalse();
    }

    [Test]
    public async Task Changes_apply_to_the_formatted_text()
    {
#pragma warning disable ASCA0001
        const string Source =
            "int a\n" +
            "=\n" +
            "1;";
#pragma warning restore ASCA0001

        GapTable gaps = Create(Source);
        int equals = IndexOf(gaps, "=");
        int one = IndexOf(gaps, "1");

        _ = gaps.WriteGap(
            equals,
            default,
            SyntaxFactory.TriviaList(SyntaxFactory.Space)
        );

        _ = gaps.WriteGap(
            one,
            default,
            SyntaxFactory.TriviaList(SyntaxFactory.Space)
        );

        List<TextChange> changes = gaps.GetChanges();

        string applied =
            SourceText.From(Source)
                .WithChanges(changes)
                .ToString();

        await Assert.That(changes.Count).IsEqualTo(2);
        await Assert.That(applied).IsEqualTo("int a = 1;");
    }

    [Test]
    public async Task Token_text_overrides_are_reported_and_break_lines()
    {
        GapTable gaps = Create("int a = 1; int b;");
        int one = IndexOf(gaps, "1");

        bool written = gaps.WriteTokenText(one, "1\n");

        await Assert.That(written).IsTrue();

        await Assert
            .That(
                gaps.GetChanges()
                    .Single()
                    .NewText
            )
            .IsEqualTo("1\n");

        await Assert.That(gaps.OnSameLine(0, IndexOf(gaps, "b")))
            .IsFalse();
    }

    [Test]
    public async Task Very_long_token_streams_are_indexed_without_recursion()
    {
        string source =
            "int a = "
            + string.Join(" + ", Enumerable.Repeat("a", 5_000))
            + ";";

        GapTable gaps = Create(source);

        await Assert.That(gaps.Count).IsEqualTo(10_004);

        await Assert.That(gaps.OnSameLine(0, gaps.Count - 2))
            .IsTrue();
    }

    private static GapTable Create(string text) =>
        new(
            CSharpSyntaxTree
                .ParseText(
                    text,
                    new CSharpParseOptions(kind: SourceCodeKind.Script)
                )
                .GetRoot(),
            CancellationToken.None
        );

    private static string GetText(GapTable gaps) =>
        SourceText.From(gaps.Root.ToFullString())
            .WithChanges(gaps.GetChanges())
            .ToString();

    private static int IndexOf(GapTable gaps, string text)
    {
        for (int index = 0; index < gaps.Count; index++)
        {
            if (gaps[index].Text == text)
            {
                return index;
            }
        }

        return -1;
    }
}

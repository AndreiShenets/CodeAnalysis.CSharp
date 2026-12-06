using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

/// <summary>
/// Engine-level regressions: each fix is idempotent and leaves nothing to report, and analysis reports exactly the
/// outermost owners whose formatting changes the text.
/// </summary>
public class StagedFormatterTests
{
    [Test]
    public async Task Comments_and_disabled_directive_text_keep_their_place_while_active_code_formats()
    {
        const string Source =
            """
            class C
            {
                void M() { // trailing
                    // standalone
            #if DEBUG
                    int a  =  1;
            #else
                 int  b = 2;
            #endif
                    /* block */ return; }
            }
            """;

        await AssertFormat(
            Source,
            """
            class C
            {
                void M()
                { // trailing
                    // standalone
            #if DEBUG
                    int a  =  1;
            #else
                    int b = 2;
            #endif
                    /* block */
                    return;
                }
            }
            """,
            ["MethodDeclaration void M() { // trailing"]
        );
    }

    [Test]
    public async Task Pragma_disabled_member_stays_as_written_and_the_member_after_restore_formats()
    {
        const string Source =
            """
            class C
            {
            #pragma warning disable ASCA0001
                void A() { return; }
            #pragma warning restore ASCA0001
                void B() { return; }
            }
            """;

        await AssertFormat(
            Source,
            """
            class C
            {
            #pragma warning disable ASCA0001
                void A() { return; }
            #pragma warning restore ASCA0001
                void B()
                {
                    return;
                }
            }
            """,
            ["Block { return; }"]
        );
    }

    [Test]
    public async Task Pragma_disabled_statement_keeps_its_spacing_and_the_statement_after_restore_formats()
    {
        const string Source =
            """
            class C
            {
                void M()
                {
            #pragma warning disable ASCA0001
                    int  a  =  1;
            #pragma warning restore ASCA0001
                    int  b  =  2;
                }
            }
            """;

        await AssertFormat(
            Source,
            """
            class C
            {
                void M()
                {
            #pragma warning disable ASCA0001
                    int  a  =  1;
            #pragma warning restore ASCA0001
                    int b = 2;
                }
            }
            """,
            ["VariableDeclaration int  b  =  2"]
        );
    }

    // Escaped: a bare CR inside the disabled region is the subject.
    [Test]
    public async Task Pragma_disabled_line_ending_before_an_omitted_array_size_stays_as_written()
    {
#pragma warning disable ASCA0001
        const string Source =
            "class C\n" +
            "{\n" +
            "    int[,] a = new int[\n" +
            "#pragma warning disable ASCA0001\n" +
            ",\r" +
            "#pragma warning restore ASCA0001\n" +
            "] { { 1 } };\n" +
            "}\n";
#pragma warning restore ASCA0001

        string actual = Format(Source);

        await Assert.That(actual).Contains(",\r#pragma warning restore ASCA0001");
    }

    [Test]
    public async Task Text_first_raw_string_realigns_with_relative_indentation_kept()
    {
        const string Source =
            """"
            class C
            {
                string M() =>
                        """
                          text
                            indented
                          """;
            }
            """";

        await AssertFormat(
            Source,
            """"
            class C
            {
                string M() =>
                    """
                    text
                      indented
                    """;
            }
            """",
            ["ArrowExpressionClause =>"]
        );
    }

    [Test]
    public async Task Interpolation_first_raw_string_realigns_with_its_text_lines()
    {
        const string Source =
            """"
            class C
            {
                string M(int x) =>
                        $"""
                          {x} first
                          text {x}
                          """;
            }
            """";

        await AssertFormat(
            Source,
            """"
            class C
            {
                string M(int x) =>
                    $"""
                    {x} first
                    text {x}
                    """;
            }
            """",
            ["ArrowExpressionClause =>"]
        );
    }

    [Test]
    public async Task Diagnostics_report_each_outermost_changing_owner_and_not_its_unchanged_ancestor()
    {
        const string Source =
            """
            namespace Outer
            {
                namespace Inner { struct S { } }
                namespace Other { struct T { } }
            }
            """;

        await AssertFormat(
            Source,
            """
            namespace Outer
            {
                namespace Inner
                {
                    struct S { }
                }

                namespace Other
                {
                    struct T { }
                }
            }
            """,
            [
                "NamespaceDeclaration namespace Inner { struct S { } }",
                "NamespaceDeclaration namespace Other { struct T { } }"
            ]
        );
    }

    [Test]
    public async Task Formatted_code_reports_nothing_and_formats_to_itself()
    {
        const string Source =
            """
            class C
            {
                void M()
                {
                    return;
                }
            }
            """;

        await AssertFormat(Source, Source, []);
    }

    [Test]
    public async Task Nested_overwidth_calls_format_in_one_pass()
    {
        const string Source =
            """
            class C
            {
                int M(int value) => Outer(Middle(Inner(value, value, value), Inner(value, value, value)), Middle(Inner(value, value, value), value));

                int Outer(int first, int second) => first;

                int Middle(int first, int second) => first;

                int Inner(int first, int second, int third) => first;
            }
            """;

        await AssertFormat(
            Source,
            """
            class C
            {
                int M(
                    int value
                ) =>
                    Outer(
                        Middle(Inner(value, value, value), Inner(value, value, value)),
                        Middle(Inner(value, value, value), value)
                    );

                int Outer(int first, int second) => first;

                int Middle(int first, int second) => first;

                int Inner(int first, int second, int third) => first;
            }
            """,
            [
                "ParameterList (int value)",
                "ArrowExpressionClause => Outer(Middle(Inner(value, value, value), Inner(value, value, value)), Middle(Inner(value, value, value), value))"
            ]
        );
    }

    [Test]
    public async Task Pragma_disabled_region_open_to_the_file_end_stays_as_written()
    {
        const string Source =
            """
            #pragma warning disable ASCA0001
            class C { }
            #pragma warning restore ASCA0001
            #pragma warning disable ASCA0001
                // suppressed comment at EOF

            """;

        await AssertFormat(Source, Source, []);
    }

    [Test]
    public async Task Conditional_access_leading_its_line_after_a_directive_keeps_the_directive_in_column_zero()
    {
        const string Source =
            """
            class C
            {
                object? M(string? s) =>
                    s
            #if true
                        ?
                        .ToString();
            #else
                        ;
            #endif
            }
            """;

        await AssertFormat(
            Source,
            """
            class C
            {
                object? M(string? s) =>
                    s
            #if true
                        ?.ToString();
            #else
                        ;
            #endif
            }
            """,
            ["ConditionalAccessExpression s"]
        );
    }

    [Test]
    public async Task Omitted_type_arguments_add_no_width_to_a_joined_line()
    {
        const string Source =
            """
            class C { object t = typeof(System.Func<
                    ,,,,>); }
            """;

        await AssertFormat(
            Source,
            """
            class C
            {
                object t = typeof(System.Func<,,,,>);
            }
            """,
            ["ClassDeclaration class C { object t = typeof(System.Func<"],
            maxLineLength: 41
        );
    }

    [Test]
    public async Task Very_long_binary_pattern_formats_without_stack_overflow()
    {
        string source = "class C { bool M(int x) => x is " + string.Join(" or ", Enumerable.Range(0, 5_000)) + "; }";

        string actual = Format(source);

        await Assert.That(actual).EndsWith("            or 4999;\n}");
    }

    [Test]
    public async Task Width_prediction_is_recomputed_after_a_write_moves_the_line()
    {
        const string Source =
            """
            class C
            {
                void M()
                {
                    N(first, second);
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        BlockSyntax body = root.DescendantNodes().OfType<BlockSyntax>().Single();
        ArgumentListSyntax arguments = root.DescendantNodes().OfType<ArgumentListSyntax>().Single();
        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(30, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        bool before = context.WillBeMultiline(arguments);

        bool moved =
            context.ReformatBoundary(
                body.OpenBraceToken,
                body.Statements[0],
                BoundaryLayout.Structural(6, breakRequired: true)
            );

        bool after = context.WillBeMultiline(arguments);

        await Assert.That(before).IsFalse();
        await Assert.That(moved).IsTrue();
        await Assert.That(after).IsTrue();
    }

    /// <summary>
    /// Asserts the fix, that it is idempotent and leaves nothing to report, and the reported owners as
    /// <c>Kind text</c>, where text is the reported span's first line.
    /// </summary>
    private static async Task AssertFormat(string source, string expected, string[] expectedOwners, uint maxLineLength = 120)
    {
        string actual = Format(source, maxLineLength);

        await Assert.That(actual).IsEqualTo(expected);
        await Assert.That(Analyze(source, maxLineLength)).IsEquivalentTo(expectedOwners);
        await Assert.That(Format(actual, maxLineLength)).IsEqualTo(actual);
        await Assert.That(Analyze(actual, maxLineLength)).IsEmpty();
    }

    private static string Format(string source, uint maxLineLength = 120)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
        List<TextChange> changes =
            StagedFormatter.Format(
                tree.GetRoot(),
                CreateOptions(maxLineLength),
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        return SourceText.From(source).WithChanges(changes).ToString();
    }

    private static string[] Analyze(string source, uint maxLineLength = 120)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

        return StagedFormatter.Analyze(
                tree.GetRoot(),
                CreateOptions(maxLineLength),
                TestSemanticModels.Create(tree),
                CancellationToken.None
            )
            .Select(owner => $"{owner.Owner.Kind()} {source.Substring(owner.ReportedSpan.Start, owner.ReportedSpan.Length).Split('\n')[0]}")
            .ToArray();
    }

    private static FormattingOptions CreateOptions(uint maxLineLength) =>
        new(maxLineLength, IndentStyle.Space, 4, EndOfLine.Lf);
}

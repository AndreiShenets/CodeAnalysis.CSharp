using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NSubstitute;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.Block;

public class AllHostsTests
{
    [Test]
    public async Task No_diagnostic_for_independent_deep_lambda_block_at_settled_width_limit()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    System.Action M() => () => { { { /* short */ }  } };
                }
                """
            );

        BlockSyntax block = method.DescendantNodes().OfType<BlockSyntax>().Last();
        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "31";
                return true;
            }
        );

        await Assert.That(block.Analyze(options, CancellationToken.None)).IsFalse();
        SyntaxNode root = block.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(block, block.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                System.Action M() => () => { { { /* short */ }  } };
            }
            """
        );

        await T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Action M() => () => { { { /* short */ }  } };↑
                }
                """,
                """
                class C
                {
                    System.Action M() =>
                        () => {
                            {
                                { /* short */ }
                            }
                        };
                }
                """
            );
    }

    [Test]
    public async Task No_diagnostic_for_independent_nested_lambda_block_ignores_future_ancestor_layout()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    System.Action M() => () => { { /* short */ } };
                }
                """
            );

        BlockSyntax block = method.DescendantNodes().OfType<BlockSyntax>().Last();
        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "25";
                return true;
            }
        );

        await Assert.That(block.Analyze(options, CancellationToken.None)).IsFalse();
        SyntaxNode root = block.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(block, block.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                System.Action M() => () => { { /* short */ } };
            }
            """
        );
    }

    [Test]
    public Task Fix_nested_lambda_block_after_method_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Action M() => () => { { /* short */ } };↑
                }
                """,
                """
                class C
                {
                    System.Action M() =>
                        () => {
                            { /* short */
                            }
                        };
                }
                """
            );

    [Test]
    public async Task No_diagnostic_for_independent_later_block_ignores_unvisited_sibling_width()
    {
        FieldDeclarationSyntax field =
            CSharpSyntaxTree.ParseFirst<FieldDeclarationSyntax>(
                """
                class C
                {
                    System.Action A = () => { /* a */ }, B = () => { /* b */ };
                }
                """
            );

        BlockSyntax block = field.DescendantNodes().OfType<BlockSyntax>().Last();
        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "40";
                return true;
            }
        );

        await Assert.That(block.Analyze(options, CancellationToken.None)).IsFalse();
        SyntaxNode root = block.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(block, block.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                System.Action A = () => { /* a */ }, B = () => { /* b */ };
            }
            """
        );
    }

    [Test]
    [Skip("Width coordination between a method body and a following field is unspecified. Revisit expected output and remove this skip when specified.")]
    public Task Fix_later_field_block_measures_completed_method_body_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { /* a */ }↑ System.Action B = () => ↓{ /* b */ }↑;
                }
                """,
                """
                class C
                {
                    void M()
                    { /* a */
                    } System.Action B = () => { /* b */ };
                }
                """
            );

    [Test]
    [Skip("Width coordination between if/else blocks is unspecified. Revisit expected output and remove this skip when specified.")]
    public Task Fix_else_comment_block_measures_completed_if_block_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        if (true) { /* a */ } else { /* b */ }
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        if (true) { /* a */
                        } else { /* b */ }
                    }
                }
                """
            );

    [Test]
    [Skip("Width coordination between adjacent field declarations is unspecified. Revisit expected output and remove this skip when specified.")]
    public Task Fix_later_member_block_measures_completed_exterior_prefix_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(55)
            .VerifyAsync(
                """
                class C
                {
                    System.Action A = () => ↓{ /* a */ }↑; System.Action B = () => ↓{ /* b */ }↑;
                }
                """,
                """
                class C
                {
                    System.Action A = () => { /* a */
                    }; System.Action B = () => { /* b */ };
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_fitting_later_field_block_after_sibling_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    System.Action A = () => { /* a */
                    }, B = () => { /* b */ };
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_fitting_else_block_after_if_block_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        if (true) { /* a */
                        } else { /* b */ }
                    }
                }
                """
            );

    [Test]
    [Skip("Formatting of comma-separated field declarations and their block width coordination is unspecified. Revisit expected output and remove this skip when specified.")]
    public Task Fix_later_field_lambda_block_measures_completed_sibling_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    System.Action A = () => ↓{ /* a */ }↑, B = () => ↓{ /* b */ }↑;
                }
                """,
                """
                class C
                {
                    System.Action A = () => { /* a */
                    }, B = () => { /* b */ };
                }
                """
            );

    [Test]
    public async Task Fix_independent_nested_comment_block_preserves_both_exterior_boundaries()
    {
        BlockSyntax block =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M() {  { /* 12345678901234567890 */ }   System.Console.WriteLine(1); }
                }
                """
            ).Body!.Statements.OfType<BlockSyntax>().Single();

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "30";
                return true;
            }
        );

        SyntaxNode root = block.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(block, block.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                void M() {  { /* 12345678901234567890 */
                    }   System.Console.WriteLine(1); }
            }
            """
        );

        await T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() {  { /* 12345678901234567890 */ }   System.Console.WriteLine(1); }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        { /* 12345678901234567890 */
                        }
                        System.Console.WriteLine(1);
                    }
                }
                """
            );
    }

    [Test]
    public async Task No_diagnostic_for_independent_lambda_comment_block_ignores_future_method_placement()
    {
        BlockSyntax block =
            CSharpSyntaxTree.ParseFirst<BlockSyntax>(
                """
                class C
                {
                    System.Action M() => () => { /* 1234567890 */ };
                }
                """
            );

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "30";
                return true;
            }
        );

        await Assert.That(block.Analyze(options, CancellationToken.None)).IsFalse();
        SyntaxNode root = block.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(block, block.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                System.Action M() => () => { /* 1234567890 */ };
            }
            """
        );
    }

    [Test]
    [Skip("Lambda/method width cooperation needs specification under scoped ownership. Revisit expected output and remove this skip when specified; do not preview ancestors.")]
    public Task Fix_lambda_comment_block_after_method_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Action M() => () => { /* 1234567890 */ };↑
                }
                """,
                """
                class C
                {
                    System.Action M() =>
                        () => { /* 1234567890 */
                        };
                }
                """
            );

    [Test]
    public Task Fix_static_constructor_destructor_and_operator_blocks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    static C() ↓{ System.Console.WriteLine(0); }↑
                    ~C() ↓{ System.Console.WriteLine(1); }↑
                    public static C operator +(C left, C right) ↓{ return left; }↑
                    public static implicit operator int(C value) ↓{ return 0; }↑
                }
                """,
                """
                class C
                {
                    static C() {
                        System.Console.WriteLine(0);
                    }
                    ~C() {
                        System.Console.WriteLine(1);
                    }
                    public static C operator +(C left, C right) {
                        return left;
                    }
                    public static implicit operator int(C value) {
                        return 0;
                    }
                }
                """
            );

    [Test]
    public Task Fix_property_indexer_and_event_accessor_blocks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int P
                    {
                        get ↓{ return 0; }↑
                        set ↓{ System.Console.WriteLine(value); }↑
                    }
                    int this[int index] { get ↓{ return index; }↑ }
                    event System.Action E
                    {
                        add ↓{ System.Console.WriteLine(value); }↑
                        remove ↓{ System.Console.WriteLine(value); }↑
                    }
                }
                """,
                """
                class C
                {
                    int P
                    {
                        get {
                            return 0;
                        }
                        set {
                            System.Console.WriteLine(value);
                        }
                    }
                    int this[int index] { get {
                        return index;
                    } }
                    event System.Action E
                    {
                        add {
                            System.Console.WriteLine(value);
                        }
                        remove {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_control_flow_blocks_preserves_host_headers_and_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    C() ↓{
                        if (true) { ; } else { ; }
                        while (false) { break; }
                        do { ; } while (false);
                        for (int i = 0; i < 1; i++) { ; }
                        foreach (int i in new[] { 1 }) { ; }
                        lock (this) { ; }
                        using (var stream = new System.IO.MemoryStream()) { ; }
                        checked { ; }
                        unchecked { ; }
                        try { ; } catch (System.Exception) { ; } finally { ; }
                        switch (0) { case 0: { break; } }
                    }↑
                }
                """,
                """
                class C
                {
                    C() {
                        if (true) {
                            ;
                        } else {
                            ;
                        }
                        while (false) {
                            break;
                        }
                        do {
                            ;
                        } while (false);
                        for (int i = 0; i < 1; i++) {
                            ;
                        }
                        foreach (int i in new[] { 1 }) {
                            ;
                        }
                        lock (this) {
                            ;
                        }
                        using (var stream = new System.IO.MemoryStream()) {
                            ;
                        }
                        checked {
                            ;
                        }
                        unchecked {
                            ;
                        }
                        try {
                            ;
                        } catch (System.Exception) {
                            ;
                        } finally {
                            ;
                        }
                        switch (0) { case 0: {
                            break;
                        } }
                    }
                }
                """
            );

    [Test]
    public Task Fix_supported_lists_through_unsupported_intermediaries_are_absorbed_by_outer_block() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    C()
                    ↓{
                        if (true)
                        {
                            void Local(
                int value
                ) { }
                            System.Action<int> action = (
                int value
                ) => { };
                        }
                    }↑
                }
                """,
                """
                class C
                {
                    C()
                    {
                        if (true)
                        {
                            void Local(
                                int value
                            ) { }
                            System.Action<int> action = (
                                int value
                            ) => { };
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_top_level_nested_blocks_and_local_function() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓{ { System.Console.WriteLine(1); } void Local() { return; } }↑
                """,
                """
                {
                    {
                        System.Console.WriteLine(1);
                    }
                    void Local() {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_simple_lambda_and_anonymous_method_blocks_inside_field_initializers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    System.Action<int> first = value => ↓{ System.Console.WriteLine(value); }↑;
                    System.Action second = delegate ↓{ System.Console.WriteLine(2); }↑;
                    System.Action third = () => ↓{ System.Console.WriteLine(3); }↑;
                }
                """,
                """
                class C
                {
                    System.Action<int> first = value => {
                        System.Console.WriteLine(value);
                    };
                    System.Action second = delegate {
                        System.Console.WriteLine(2);
                    };
                    System.Action third = () => {
                        System.Console.WriteLine(3);
                    };
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_compact_blocks_and_unsupported_parent_placement() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C() { }
                ~C() {}
                int P { set { } }
                System.Action action = () => { /* short */ };
                void M()
                {
                    { }
                    if (true) {}
                    void Local() { }
                    System.Action other = delegate { };
                }
            }
            """
        );

    [Test]
    public Task Fix_nested_comment_boundaries_use_custom_indentation_preserving_statement_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                  C() ↓{
                if (true) {

                /* leading
                 shifted */ System.Console.WriteLine(
                 "literal"); // attached

                // end

                }
                  }↑
                }
                """,
                """
                class C
                {
                  C() {
                    if (true) {
                      /* leading
                       shifted */
                      System.Console.WriteLine(
                 "literal"); // attached
                      // end
                    }
                  }
                }
                """
            );

    [Test]
    [Skip("If-header/block width cooperation needs specification under scoped ownership. Revisit expected output and remove this skip when specified.")]
    public Task Fix_nested_comment_only_width_uses_its_own_host_context() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { if (true) { /* short */ } }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        if (true) { /* short */
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_outer_placement_keeps_nested_comment_block_compact_when_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { { /* short */ } }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        { /* short */ }
                    }
                }
                """
            );

    [Test]
    public Task Fix_constructor_list_does_not_expand_comment_block_after_sibling_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    C↓(int first,
                int second)↑ { /* short */ }
                }
                """,
                """
                class C
                {
                    C(
                        int first,
                        int second
                    ) { /* short */ }
                }
                """
            );

    [Test]
    public async Task No_diagnostic_for_independent_nested_comment_block_without_parent_preview()
    {
        BlockSyntax block =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M() { { /* short */ } }
                }
                """
            ).Body!.Statements.OfType<BlockSyntax>().Single();

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "25";
                return true;
            }
        );

        await Assert.That(block.Analyze(options, CancellationToken.None)).IsFalse();
        await Assert.That(block.Fix(options, CancellationToken.None)!.ToFullString()).IsEqualTo("{ /* short */ } ");
    }

    [Test]
    [Skip("One-pass method/lambda composition needs an agreed scope-preserving contract. Remove this skip when specified and implemented; do not predict expansion by scanning descendant blocks.")]
    public Task Fix_expression_body_with_compact_lambda_block_is_stable_after_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Func<int> M() => () => { return 1; };↑
                }
                """,
                """
                class C
                {
                    System.Func<int> M() =>
                        () => {
                            return 1;
                        };
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_constructor_block_when_only_surrounding_members_exceed_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C
                {
                    C() { /* short */ } int field;
                }
                """
            );

    [Test]
    public Task Fix_constructor_block_internals_preserves_host_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public
                  C() : base() ↓{ System.Console.WriteLine(1); return; }↑
                }
                """,
                """
                class C
                {
                    public
                  C() : base() {
                        System.Console.WriteLine(1);
                        return;
                    }
                }
                """
            );
}

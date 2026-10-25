using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

public class DirectOperationTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(AttributeListSyntax),
        Boundaries = Boundary.AttributeSequence | Boundary.ChildInterior
    )]
    public async Task ReformatAttributeSequence_preserves_first_start_list_and_member_interiors()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                    [assembly: System.CLSCompliant(
                  true)] [module: System.Security.UnverifiableCode] class C
                 {
                   void M(
                  int value) { return; }
                 }
                """
            ).GetCompilationUnitRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatAttributeSequence(options, 0, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            """
                [assembly: System.CLSCompliant(
              true)]
            [module: System.Security.UnverifiableCode]
            class C
             {
               void M(
              int value) { return; }
             }
            """
        );

        await Assert.That(result.GetLeadingTrivia().ToFullString()).IsEqualTo(root.GetLeadingTrivia().ToFullString());
        await Assert.That(
            result.AttributeLists.Select(list => list.ToString()).SequenceEqual(root.AttributeLists.Select(list => list.ToString()))
        ).IsTrue();

        await Assert.That(result.Members[0].ToString()).IsEqualTo(root.Members[0].ToString());

        (CompilationUnitSyntax second, bool secondChanged) =
            result.ReformatAttributeSequence(options, 0, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(secondChanged).IsFalse();
        await Assert.That(ReferenceEquals(second, result)).IsTrue();
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Entry = typeof(AttributeListSyntax),
        Boundaries = Boundary.AttributeSequence | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment,
        InputEndOfLine = InputLineEnding.Mixed,
        FinalNewline = FinalNewline.Present
    )]
    public async Task ReformatAttributeSequence_preserves_eof_without_following_code()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                "[assembly: System.CLSCompliant(true)]\r\n    [module: System.Security.UnverifiableCode]\r\n\r\n  // EOF\r \t\r\n"
            ).GetCompilationUnitRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, "lf");
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatAttributeSequence(options, 0, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            "[assembly: System.CLSCompliant(true)]\n[module: System.Security.UnverifiableCode]\r\n\r\n  // EOF\r \t\r\n"
        );

        await Assert.That(result.EndOfFileToken.ToFullString()).IsEqualTo(root.EndOfFileToken.ToFullString());
        await Assert.That(result.AttributeLists.Last().GetTrailingTrivia().ToFullString())
            .IsEqualTo(root.AttributeLists.Last().GetTrailingTrivia().ToFullString());

        (CompilationUnitSyntax second, bool secondChanged) =
            result.ReformatAttributeSequence(options, 0, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(secondChanged).IsFalse();
        await Assert.That(ReferenceEquals(second, result)).IsTrue();
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.ChildInterior,
        Trivia = TriviaKind.Literal | TriviaKind.MultilineComment
    )]
    public async Task ReformatEntryStarts_preserves_import_statement_and_declaration_interiors()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """"
                    using
                      Alias = System.String; const string text = @"first
                  exact"; System.Console.WriteLine(text); if (text.Length > 0) { System.Console.WriteLine(text); }
                    class C { void M(
                  int value) { /* delegated
                  exact */ return; } }
                """"
            ).GetCompilationUnitRoot();

        (CompilationUnitSyntax result, bool changed) = Reformat(root);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            """"
            using
                  Alias = System.String;
            const string text = @"first
              exact";
            System.Console.WriteLine(text);
            if (text.Length > 0) { System.Console.WriteLine(text); }
            class C { void M(
              int value) { /* delegated
              exact */ return; } }
            """"
        );

        await Assert.That(
            result.Usings.Select(entry => entry.ToString()).SequenceEqual(root.Usings.Select(entry => entry.ToString()))
        ).IsTrue();

        await Assert.That(
            result.Members.Select(entry => entry.ToString()).SequenceEqual(root.Members.Select(entry => entry.ToString()))
        ).IsTrue();

        await AssertStable(result);
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(AttributeListSyntax),
        Boundaries = Boundary.BetweenEntries | Boundary.AttributeSequence | Boundary.ChildInterior
    )]
    public async Task ReformatEntryStarts_does_not_take_attribute_sequence_or_first_member_boundaries()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                [assembly: System.CLSCompliant(true)
                  ] [module: System.Security.UnverifiableCode]   class A { } class B { }
                """
            ).GetCompilationUnitRoot();

        (CompilationUnitSyntax result, bool changed) = Reformat(root);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            [assembly: System.CLSCompliant(true)
              ] [module: System.Security.UnverifiableCode]   class A { }
            class B { }
            """
        );

        await Assert.That(result.AttributeLists.ToFullString()).IsEqualTo(root.AttributeLists.ToFullString());
        await Assert.That(result.Members[0].ToString()).IsEqualTo(root.Members[0].ToString());
        await Assert.That(result.Members[0].GetLeadingTrivia().ToFullString())
            .IsEqualTo(root.Members[0].GetLeadingTrivia().ToFullString());

        await AssertStable(result);
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(NamespaceDeclarationSyntax),
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior
    )]
    public async Task ReformatEntryStarts_is_independent_of_tree_attachment_and_retains_child_annotations()
    {
        CompilationUnitSyntax parsed =
            CSharpSyntaxTree.ParseText(
                """
                    namespace First { using System; using System.Collections.Generic;
                   class A { } class B { }
                  } namespace Second { }
                """
            ).GetCompilationUnitRoot();

        SyntaxAnnotation annotation = new("isolation");
        CompilationUnitSyntax annotated =
            parsed.ReplaceNode(parsed.Members[0], parsed.Members[0].WithAdditionalAnnotations(annotation));

        CompilationUnitSyntax detached =
            SyntaxFactory.CompilationUnit(
                annotated.Externs,
                annotated.Usings,
                annotated.AttributeLists,
                annotated.Members,
                annotated.EndOfFileToken
            );

        (CompilationUnitSyntax attachedResult, bool attachedChanged) = Reformat(annotated);
        (CompilationUnitSyntax detachedResult, bool detachedChanged) = Reformat(detached);

        await Assert.That(attachedChanged).IsTrue();
        await Assert.That(detachedChanged).IsTrue();
        await Assert.That(attachedResult.ToFullString()).IsEqualTo(
            """
            namespace First { using System; using System.Collections.Generic;
               class A { } class B { }
              }
            namespace Second { }
            """
        );

        await Assert.That(detachedResult.ToFullString()).IsEqualTo(attachedResult.ToFullString());
        await Assert.That(attachedResult.Members[0].ToString()).IsEqualTo(parsed.Members[0].ToString());
        await Assert.That(detachedResult.Members[0].HasAnnotation(annotation)).IsTrue();
        await AssertStable(attachedResult);
        await AssertStable(detachedResult);
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(FileScopedNamespaceDeclarationSyntax),
        Boundaries = Boundary.BetweenSections | Boundary.ChildInterior
    )]
    public async Task ReformatEntryStarts_does_not_simulate_file_scoped_namespace_formatting()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                using System; namespace N;
                   using System.Collections.Generic; using static System.Math;
                  class A { void M() { return; } } class B { }
                """
            ).GetCompilationUnitRoot();

        (CompilationUnitSyntax result, bool changed) = Reformat(root);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            using System;
            namespace N;
               using System.Collections.Generic; using static System.Math;
              class A { void M() { return; } } class B { }
            """
        );

        await Assert.That(result.Members[0].ToString()).IsEqualTo(root.Members[0].ToString());
        await AssertStable(result);
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.BetweenSections | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment | TriviaKind.Directive,
        InputEndOfLine = InputLineEnding.Mixed,
        FinalNewline = FinalNewline.Present
    )]
    public async Task ReformatEntryStarts_preserves_eof_token_and_last_entry_trailing_trivia_exactly()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                "using System; class A { }  // attached\r\n\r\n  // final\r\n #region EOF\r #endregion\r\n \t\r"
            ).GetCompilationUnitRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, "lf");

        (CompilationUnitSyntax result, bool changed) = Reformat(root, options);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            "using System;\nclass A { }  // attached\r\n\r\n  // final\r\n #region EOF\r #endregion\r\n \t\r"
        );

        await Assert.That(result.EndOfFileToken.ToFullString()).IsEqualTo(root.EndOfFileToken.ToFullString());
        await Assert.That(result.Members[0].GetTrailingTrivia().ToFullString())
            .IsEqualTo(root.Members[0].GetTrailingTrivia().ToFullString());

        await AssertStable(result, options);
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenSections | Boundary.EndOfFile,
        Gaps = Gap.MultipleBlankLines
    )]
    public async Task ReformatEntryStarts_keeps_canonical_grouping_and_unavoidable_width_without_replacement()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """


                using System.Collections.Generic;


                class UnavoidablyOverlongClassName { }


                """
            ).GetCompilationUnitRoot();

        FormattingOptions options = new(20, IndentStyle.Space, 4, null);

        (CompilationUnitSyntax result, bool changed) = Reformat(root, options);

        await Assert.That(changed).IsFalse();
        await Assert.That(ReferenceEquals(result, root)).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(root.ToFullString());
        await AssertStable(result, options);
    }

    private static (CompilationUnitSyntax Node, bool Changed) Reformat(
        CompilationUnitSyntax root,
        FormattingOptions? options = null
    )
    {
        options ??= new FormattingOptions(120, IndentStyle.Space, 4, null);
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        return root.ReformatEntryStarts(options, SyntaxFactory.LineFeed, CancellationToken.None);
    }

    private static async Task AssertStable(CompilationUnitSyntax root, FormattingOptions? options = null)
    {
        (CompilationUnitSyntax second, bool changed) = Reformat(root, options);

        await Assert.That(changed).IsFalse();
        await Assert.That(ReferenceEquals(second, root)).IsTrue();
        await Assert.That(second.ToFullString()).IsEqualTo(root.ToFullString());
    }
}

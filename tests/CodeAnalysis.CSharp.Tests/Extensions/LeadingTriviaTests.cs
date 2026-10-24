using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class LeadingTriviaTests
{
    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf
    )]
    public async Task ReformatLeadingTrivia_returns_not_changed_when_no_leading_trivia()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C { }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, "lf");

        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        (_, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    indentStyle: options.IndentStyle,
                    indentSize: options.IndentSize,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        await Assert.That(changed).IsFalse();
    }
}

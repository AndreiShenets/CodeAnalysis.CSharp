using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class AttributeHostSyntaxExtensionsTests
{
    [Test]
    public async Task Multiline_host_separates_sequence_without_rewriting_first_start_or_unowned_header()
    {
        PropertyDeclarationSyntax property =
            CSharpSyntaxTree.ParseFirst<PropertyDeclarationSyntax>(
                """
                class C
                {
                    [System.Obsolete][System.CLSCompliant(false)] public
                 int P => 0;
                }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);
        SyntaxTrivia newLine = options.CreateEndOfLineTrivia(property, CancellationToken.None);

        (PropertyDeclarationSyntax result, bool changed) =
            property.ReformatAttributeSequence(options, 1, newLine, CancellationToken.None);

        await Assert.That(changed).IsTrue();

        await Assert.That(result.GetLeadingTrivia().ToFullString()).IsEqualTo(
            property.GetLeadingTrivia().ToFullString()
        );

        await Assert.That(result.ToString()).IsEqualTo(
            """
            [System.Obsolete]
                [System.CLSCompliant(false)]
                public
             int P => 0;
            """
        );
    }

    [Test]
    public async Task Width_context_excludes_declaration_neighbors_but_retains_containing_entry_line()
    {
        ClassDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C
                {
                    [System.Obsolete] void M() { } int extraordinarilyLongFieldName;
                    System.Func<int> f = [System.Obsolete] () => 0;
                }
                """
            );

        MethodDeclarationSyntax method = (MethodDeclarationSyntax)declaration.Members[0];

        ParenthesizedLambdaExpressionSyntax lambda =
            declaration.DescendantNodes().OfType<ParenthesizedLambdaExpressionSyntax>().Single();

        FormattingOptions atEntryLimit = new(51, IndentStyle.Space, 4, EndOfLine.Infer);
        FormattingOptions aboveEntryLimit = new(50, IndentStyle.Space, 4, EndOfLine.Infer);
        SyntaxTrivia newLine = atEntryLimit.CreateEndOfLineTrivia(declaration, CancellationToken.None);

        await Assert.That(
            method.IsAttributeLineLengthExceeded(
                method.AttributeLists[0],
                aboveEntryLimit,
                CancellationToken.None
            )
        ).IsFalse();

        await Assert.That(
            lambda.IsAttributeLineLengthExceeded(
                lambda.AttributeLists[0],
                atEntryLimit,
                CancellationToken.None
            )
        ).IsFalse();

        await Assert.That(
            lambda.IsAttributeLineLengthExceeded(
                lambda.AttributeLists[0],
                aboveEntryLimit,
                CancellationToken.None
            )
        ).IsTrue();

        (ParenthesizedLambdaExpressionSyntax result, bool changed) =
            lambda.ReformatAttributeSequence(atEntryLimit, 1, newLine, CancellationToken.None);

        await Assert.That(changed).IsFalse();
        await Assert.That(result.ToFullString()).IsEqualTo(lambda.ToFullString());
    }
}

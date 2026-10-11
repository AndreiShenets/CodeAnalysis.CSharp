using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NSubstitute;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class AnalysisTests
{
    [Test]
    public async Task Analyze_attached_clause_requests_actual_method_owner_cooperation()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M<T>() where T : class { return; }
                }
                """
            );

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        await Assert.That(method.ConstraintClauses[0].Analyze(options, CancellationToken.None)).IsTrue();
        await Assert.That(method.Analyze(options, CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task Analyze_attached_clause_and_method_agree_after_earlier_sufficient_body_move()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M<T>() where T : class, new()
                    { }
                }
                """
            );

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "40";
                return true;
            }
        );

        await Assert.That(method.ConstraintClauses[0].Analyze(options, CancellationToken.None)).IsFalse();
        await Assert.That(method.Analyze(options, CancellationToken.None)).IsFalse();
    }
}

using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

// False positive IDE0051: The field is used in the string interpolation in the extension blocks
#pragma warning disable IDE0051

public static partial class CSharpTestExtensions
{
    private const string AdditionalFilePrefix = "/0/AdditionalFile";

    extension<TAnalyzer>(CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithAdditionalFile(string content)
        {
            test.AddAdditionalFile(
                $"{AdditionalFilePrefix}{
                    test.TestState
                        .AdditionalFiles
                        .Count
                }.txt",
                content
            );

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AddAdditionalFile(string fileName, string content)
        {
            test.TestState
                .AdditionalFiles
                .Add((fileName, content));

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AddAdditionalFiles(params string[] contents)
        {
            foreach (string content in contents)
            {
                test.WithAdditionalFile(content);
            }

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AddAdditionalFiles(
            params (string FileName, string Content)[] files
        )
        {
            foreach ((string fileName, string content) in files)
            {
                test.AddAdditionalFile(fileName, content);
            }

            return test;
        }
    }

    extension<TAnalyzer, TFix>(CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithAdditionalFile(string content)
        {
            test.AddAdditionalFile(
                $"{AdditionalFilePrefix}{
                    test.TestState
                        .AdditionalFiles
                        .Count
                }.txt",
                content
            );

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFile(string fileName, string content)
        {
            test.TestState
                .AdditionalFiles
                .Add((fileName, content));

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFiles(params string[] contents)
        {
            foreach (string content in contents)
            {
                test.WithAdditionalFile(content);
            }

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFiles(
            params (string FileName, string Content)[] files
        )
        {
            foreach ((string fileName, string content) in files)
            {
                test.AddAdditionalFile(fileName, content);
            }

            return test;
        }
    }
}
#pragma warning restore IDE0051

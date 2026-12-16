using System.Collections.Immutable;
using Company.SampleService.CodeStyle.Analyzers;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Company.SampleService.UnitTests.CodeStyle;

public sealed class StatementSpacingAnalyzerTests
{
    [Fact]
    public async Task Given_ConsecutiveStatements_When_Analyzed_Then_EachOneAfterTheFirstIsReported()
    {
        // Arrange
        const string source = """
            class Sample
            {
                void Run()
                {
                    var first = 1;
                    var second = first + 1;
                    System.Console.WriteLine(second);
                }
            }
            """;

        // Act
        var diagnostics = await AnalyzeAsync(source);

        // Assert
        diagnostics.Should().HaveCount(2).And.OnlyContain(diagnostic => diagnostic.Id == StatementSpacingAnalyzer.DiagnosticId);
    }

    [Fact]
    public async Task Given_StatementsSeparatedByBlankLines_When_Analyzed_Then_NothingIsReported()
    {
        // Arrange
        const string source = """
            class Sample
            {
                int Run(int value)
                {
                    var doubled = value * 2;

                    // A comment belongs to the statement below it.
                    if (doubled > 10)
                    {
                        return 10;
                    }

                    return doubled;
                }
            }
            """;

        // Act
        var diagnostics = await AnalyzeAsync(source);

        // Assert
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ACommentRightBelowTheStatement_When_Analyzed_Then_TheBlankLineMustBeAboveTheComment()
    {
        // Arrange
        const string source = """
            class Sample
            {
                void Run()
                {
                    var first = 1;
                    // Missing the blank line above this comment.
                    System.Console.WriteLine(first);
                }
            }
            """;

        // Act
        var diagnostics = await AnalyzeAsync(source);

        // Assert
        diagnostics.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ConsecutiveStatementsInASwitchSection_When_Analyzed_Then_TheSecondIsReported()
    {
        // Arrange
        const string source = """
            class Sample
            {
                void Run(int value)
                {
                    switch (value)
                    {
                        case 1:
                            System.Console.WriteLine(value);
                            break;
                    }
                }
            }
            """;

        // Act
        var diagnostics = await AnalyzeAsync(source);

        // Assert
        diagnostics.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ConsecutiveStatements_When_TheCodeFixRuns_Then_ABlankLineSeparatesEachOne()
    {
        // Arrange
        const string source = "class Sample\r\n{\r\n    void Run()\r\n    {\r\n        var first = 1;\r\n        var second = first + 1;\r\n        System.Console.WriteLine(second);\r\n    }\r\n}\r\n";

        const string expected = "class Sample\r\n{\r\n    void Run()\r\n    {\r\n        var first = 1;\r\n\r\n        var second = first + 1;\r\n\r\n        System.Console.WriteLine(second);\r\n    }\r\n}\r\n";

        // Act
        var fixedSource = await FixAllAsync(source);

        // Assert
        fixedSource.Should().Be(expected);

        (await AnalyzeAsync(fixedSource)).Should().BeEmpty();
    }

    [Fact]
    public void Given_TheCodeFix_When_Inspected_Then_ItFixesTheRuleInBatch()
    {
        // Arrange
        var fixer = new StatementSpacingCodeFixProvider();

        // Act
        var fixableIds = fixer.FixableDiagnosticIds;

        // Assert
        fixableIds.Should().ContainSingle().Which.Should().Be(StatementSpacingAnalyzer.DiagnosticId);

        fixer.GetFixAllProvider().Should().NotBeNull();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        var compilation = Compile(CSharpSyntaxTree.ParseText(source));

        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new StatementSpacingAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();
    }

    /// <summary>Applies the fix one diagnostic at a time until none is left.</summary>
    private static async Task<string> FixAllAsync(string source)
    {
        using var workspace = new AdhocWorkspace();

        var document = workspace.CurrentSolution
            .AddProject("Sample", "Sample", LanguageNames.CSharp)
            .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddDocument("Sample.cs", SourceText.From(source));

        var fixer = new StatementSpacingCodeFixProvider();

        for (var round = 0; round < 10; round++)
        {
            var tree = await document.GetSyntaxTreeAsync();

            var diagnostics = await AnalyzeAsync((await tree!.GetTextAsync()).ToString());

            if (diagnostics.IsEmpty)
            {
                break;
            }

            var actions = new List<CodeAction>();

            var context = new CodeFixContext(document, diagnostics[0], (action, _) => actions.Add(action), CancellationToken.None);

            await fixer.RegisterCodeFixesAsync(context);

            var operations = await actions[0].GetOperationsAsync(CancellationToken.None);

            document = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution.GetDocument(document.Id)!;
        }

        return (await document.GetTextAsync()).ToString();
    }

    private static CSharpCompilation Compile(SyntaxTree tree)
    {
        return CSharpCompilation.Create(
            "StatementSpacingAnalyzerTests",
            [tree],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}

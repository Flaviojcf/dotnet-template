using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Company.SampleService.CodeStyle.Analyzers;

/// <summary>
/// Every statement is separated from the previous one in the same block by at least one blank
/// line, so each step of a method reads on its own.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StatementSpacingAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "FJC0001";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Instruções separadas por uma linha em branco",
        "Separe esta instrução da anterior com uma linha em branco",
        "Formatting",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            analysis => Analyze(analysis, ((BlockSyntax)analysis.Node).Statements),
            SyntaxKind.Block);

        context.RegisterSyntaxNodeAction(
            analysis => Analyze(analysis, ((SwitchSectionSyntax)analysis.Node).Statements),
            SyntaxKind.SwitchSection);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, SyntaxList<StatementSyntax> statements)
    {
        for (var index = 1; index < statements.Count; index++)
        {
            if (IsSeparated(statements[index - 1], statements[index]))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, statements[index].GetFirstToken().GetLocation()));
        }
    }

    /// <summary>A comment above the statement belongs to it, so the blank line goes above the comment.</summary>
    private static bool IsSeparated(StatementSyntax previous, StatementSyntax current)
    {
        var tree = current.SyntaxTree;

        var previousEnd = tree.GetLineSpan(previous.Span).EndLinePosition.Line;

        var currentStart = tree.GetLineSpan(new TextSpan(StartOf(current), 0)).StartLinePosition.Line;

        return currentStart - previousEnd >= 2;
    }

    private static int StartOf(StatementSyntax statement)
    {
        foreach (var trivia in statement.GetLeadingTrivia())
        {
            if (!IsBlank(trivia))
            {
                return trivia.SpanStart;
            }
        }

        return statement.SpanStart;
    }

    private static bool IsBlank(SyntaxTrivia trivia)
    {
        return trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia);
    }
}

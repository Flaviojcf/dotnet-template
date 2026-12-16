using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Company.SampleService.CodeStyle.Analyzers;

/// <summary>Adds the missing blank line above the statement (and above its comments).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StatementSpacingCodeFixProvider))]
[Shared]
public sealed class StatementSpacingCodeFixProvider : CodeFixProvider
{
    private const string Title = "Adicionar linha em branco antes da instrução";

    public override ImmutableArray<string> FixableDiagnosticIds => [StatementSpacingAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        var statement = root?.FindToken(context.Span.Start).Parent?.AncestorsAndSelf().OfType<StatementSyntax>().FirstOrDefault();

        if (root is null || statement is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(Title, cancellation => AddBlankLineAsync(context.Document, root, statement, cancellation), Title),
            context.Diagnostics);
    }

    private static Task<Document> AddBlankLineAsync(Document document, SyntaxNode root, StatementSyntax statement, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var newLine = root.DescendantTrivia().FirstOrDefault(trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));

        var endOfLine = newLine.IsKind(SyntaxKind.EndOfLineTrivia) ? newLine : SyntaxFactory.CarriageReturnLineFeed;

        var spaced = statement.WithLeadingTrivia(statement.GetLeadingTrivia().Insert(0, endOfLine));

        return Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(statement, spaced)));
    }
}

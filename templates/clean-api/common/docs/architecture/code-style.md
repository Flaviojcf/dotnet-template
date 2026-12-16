# Estilo de código

Regras na seção 8 do `AGENTS.md`, na raiz do repositório. O estilo é verificado no build:
`TreatWarningsAsErrors` e `EnforceCodeStyleInBuild` estão ligados no `Directory.Build.props` e
as severidades ficam no `.editorconfig`.

## FJC0001: linha em branco entre instruções

Toda instrução é separada da anterior, no mesmo bloco, por uma linha em branco. Um comentário
acima da instrução pertence a ela, então a linha em branco vai acima do comentário.

```csharp
// Erro FJC0001
var item = itemResult.Value;
await _itemRepository.AddAsync(item, cancellationToken);

// Correto
var item = itemResult.Value;

await _itemRepository.AddAsync(item, cancellationToken);
```

A regra vem do analyzer da casa, no projeto `src/Company.SampleService.CodeStyle.Analyzers`
(com code fix). Ele é ligado a todos os projetos pelo `Directory.Build.props`, exceto aos
próprios analyzers:

```xml
<ItemGroup Condition="!$(MSBuildProjectName.EndsWith('Analyzers'))">
  <ProjectReference Include="$(MSBuildThisFileDirectory)src/Company.SampleService.CodeStyle.Analyzers/Company.SampleService.CodeStyle.Analyzers.csproj"
                    OutputItemType="Analyzer"
                    ReferenceOutputAssembly="false"
                    PrivateAssets="all" />
</ItemGroup>
```

A severidade fica no `.editorconfig`:

```ini
# FJC0001: every statement separated from the previous one by a blank line
dotnet_diagnostic.FJC0001.severity = error
```

O analyzer traz um code fix ("Adicionar linha em branco antes da instrução"): na IDE
(Visual Studio, Rider ou VS Code com C# Dev Kit), aplique-o no arquivo, no projeto ou na
solução inteira.

## Outras regras verificadas no build

- Métodos, construtores e funções locais com corpo em bloco (`IDE0021`, `IDE0022`, `IDE0061`).
- Chaves em todo bloco condicional, `var` em todo lugar, namespaces com escopo de arquivo.
- Logs só via `[LoggerMessage]` (`CA1848`); veja [Logs estruturados](logging.md).

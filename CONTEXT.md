# Contexto

## Glossário

### Pacote de templates

O pacote NuGet `DotnetCleanArchitecture.TemplatePack`, do tipo `Template`, que reúne os templates `dotnet new` deste
repositório (`cleanarchapi`, `vsa-webapi` e `vsa-worker`). Cada versão publicada é imutável.

### Feature do template

Capacidade opcional que pode ser ligada ou desligada ao gerar um projeto.

### Feature de persistência

Feature do template que adiciona infraestrutura de armazenamento de dados ao projeto gerado. Várias features
de persistência podem coexistir no mesmo projeto.

### Preset

Grupo nomeado de features do template, oferecido por conveniência. Um preset não restringe quais features
individuais podem ser escolhidas.

### Variação de validação

Combinação de um template com um conjunto de opções que o CI gera, compila e testa a cada PR do pacote (por
exemplo, `vsa-worker-without-kafka`).

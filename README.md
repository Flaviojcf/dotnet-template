# Modular .NET Architecture Templates

Pacote `dotnet new` de Flaviojcf (`DotnetCleanArchitecture.TemplatePack`), publicado no GitHub Packages da conta.
Exemplos de uso ficam em `samples/`.

| Nome curto | Template | Opções (padrão) |
| --- | --- | --- |
| `cleanarchapi` | API em Clean Architecture | `--useSqlServer` (`true`), `--usePostgreSql` (`false`), `--useMongoDB` (`false`), `--useKafka` (`false`), `--useFluentValidation` (`true`), `--useAuth` (`true`), `--useSwagger` (`true`), `--useSerilog` (`true`), `--useOpenTelemetry` (`true`), `--useCiCd` (`true`) |
| `vsa-webapi` | Web API em Vertical Slice, com controllers, Refit e Polly | `--useAuth` (`true`), `--useSwagger` (`true`), `--useSerilog` (`true`), `--useOpenTelemetry` (`true`), `--useCiCd` (`true`) |
| `vsa-worker` | Worker em Vertical Slice | `--useKafka` (`true`), `--useSerilog` (`true`), `--useCiCd` (`true`) |

Todos aceitam `--serviceSlug`, o nome do componente (repositório, imagem e pasta do Infisical).
No `cleanarchapi`, os provedores de persistência podem coexistir.

## Instalar localmente

```powershell
dotnet new install . --force
```

## Gerar um projeto

```powershell
dotnet new cleanarchapi -n MinhaEmpresa.Orders
dotnet new vsa-webapi -n MinhaEmpresa.WebApi
dotnet new vsa-worker -n MinhaEmpresa.Notifications
```

## Empacotar

```powershell
dotnet pack .\DotnetCleanArchitecture.TemplatePack.csproj --configuration Release --output artifacts
dotnet new install .\artifacts\DotnetCleanArchitecture.TemplatePack.<versão>.nupkg
```

## CI e publicação

O workflow `.github/workflows/publish-template-pack.yml` roda em todo PR. Para cada
variação abaixo, ele empacota, instala o `.nupkg`, gera o projeto, confere a versão do SDK das pipelines
geradas, compila e roda `dotnet test` na solution gerada:

| Variação | Comando |
| --- | --- |
| `cleanarchapi-default` | `dotnet new cleanarchapi` |
| `cleanarchapi-postgresql` | `--useSqlServer false --usePostgreSql true` |
| `cleanarchapi-all-providers` | `--usePostgreSql true --useMongoDB true --useKafka true` |
| `cleanarchapi-minimal` | `--useFluentValidation false --useAuth false --useSwagger false --useSerilog false --useOpenTelemetry false --useCiCd false` |
| `vsa-webapi-default` | `dotnet new vsa-webapi`, mais os testes de regressão HTTP de `tests/VsaWebApi.RegressionTests` |
| `vsa-webapi-minimal` | `--useAuth false --useSwagger false --useSerilog false --useOpenTelemetry false --useCiCd false` |
| `vsa-worker-default` | `dotnet new vsa-worker` |
| `vsa-worker-without-kafka` | `--useKafka false` |

Ao mudar o conteúdo dos templates, suba a `PackageVersion` do `.csproj`. A publicação acontece com a tag
`dotnet-template-v<versão>` ou com o workflow manual; apps já gerados não mudam.

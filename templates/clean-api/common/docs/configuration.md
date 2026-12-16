# Configuração

A configuração segue o formato `appsettings` do .NET e é montada em camadas. Cada camada
sobrescreve a anterior:

| Ordem | Fonte | Onde fica | Para quê |
|---|---|---|---|
| 1 | `appsettings.json` | este repositório | Padrões comuns a todos os ambientes. **Sem segredos.** |
| 2 | `appsettings.{Ambiente}.json` | este repositório | `Development` (só máquina local) e `Test` (testes integrados) |
| 3 | `config/appsettings.json` | montado pelo chart no container (`/app/config`) | Configuração do ambiente (dsv, prd), vinda do repo de config |
| 4 | Variáveis de ambiente | Secret do Kubernetes, sincronizado do Infisical | Segredos |
| 5 | Argumentos de linha de comando | — | Ajustes pontuais |

```csharp
builder.Configuration.AddJsonFile("config/appsettings.json", optional: true, reloadOnChange: false);

builder.Configuration.AddEnvironmentVariables();

builder.Configuration.AddCommandLine(args);
```

## Repositório de config (GitOps)

O repositório `company-sample-service-config` guarda, por ambiente:

```text
environments/
  dsv.yaml               # infra: chart, kind, size, réplicas, probes, secrets.path…
  prd.yaml
  appsettings.dsv.json   # configurações da aplicação em dsv
  appsettings.prd.json   # configurações da aplicação em prd
```

O Argo entrega o conteúdo de `environments/appsettings.<amb>.json` ao chart
(`shared-lib-app-helm`), que monta o JSON em `/app/config/appsettings.json`.

## Segredos

No JSON do ambiente, um segredo **nunca** tem valor: só a referência ao Infisical, como
string.

```json
{
  "ConnectionStrings": {
    "SqlServer": "infisical:ConnectionStrings__SqlServer"
  },
  "JwtSettings": {
    "SecretKey": "infisical:JwtSettings__SecretKey"
  }
}
```

- `"infisical:<Chave>"`: chave na pasta do app no Infisical (`/apps/company-sample-service`,
  ou a `secrets.path` do `<amb>.yaml`).
- `"infisical:/apps/company-sample-service/<subpasta>#<Chave>"`: chave numa subpasta do app.

O chart tira as referências do JSON montado e transforma cada uma numa variável de ambiente com
o caminho JSON unido por `__` (ex.: `ConnectionStrings__SqlServer`), lida do Secret
sincronizado do Infisical. Como as variáveis de ambiente vêm depois do arquivo, o segredo
sempre vence. Use no Infisical o mesmo nome da variável (`ConnectionStrings__SqlServer`).

## Segredos usados pelo projeto

| Chave (variável de ambiente) | Quando existe |
|---|---|
| `ConnectionStrings__SqlServer` | `--useSqlServer` |
| `ConnectionStrings__PostgreSql` | `--usePostgreSql` |
| `MongoDb__ConnectionString` | `--useMongoDB` |
| `KafkaSettings__BootstrapServers` | `--useKafka` |
| `JwtSettings__SecretKey` (mínimo de 32 bytes) | `--useAuth` |

## Validação na inicialização

Todas as options são validadas com `ValidateOnStart()`. Se faltar um segredo, a aplicação não
sobe e o erro diz qual chave falta (ex.: `ConnectionStrings:SqlServer must be configured.`).
No cluster, o pod fica em erro em vez de subir sem a configuração.

## Desenvolvimento local

- `dotnet run --project src/Company.SampleService.WebApi` usa o perfil de
  `Properties/launchSettings.json` (ambiente `Development`), que lê os valores locais de
  `appsettings.Development.json`, compatíveis com o `docker-compose.yml`.
- `docker compose up` sobe as dependências e a API (ambiente `Docker`), com os valores locais
  passados como variáveis de ambiente no próprio `docker-compose.yml`.
- Os testes integrados usam o ambiente `Test` e informam valores fictícios na
  `CustomWebApplicationFactory`.

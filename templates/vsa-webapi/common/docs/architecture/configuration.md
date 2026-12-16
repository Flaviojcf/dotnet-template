# Configuração e segredos

## Ordem de leitura

1. `appsettings.json` — estrutura e valores comuns a todos os ambientes, **sem segredo e sem endereço de ambiente**;
2. `appsettings.<Ambiente>.json` — só local (`Development`, `Docker`, `Test`); `Development` e `Test` não vão para a imagem;
3. `config/appsettings.json` — montado pelo chart da plataforma a partir do repositório de config;
4. variáveis de ambiente — segredos do Infisical; **sempre vencem** o JSON.

```csharp
builder.Configuration
    .AddJsonFile("config/appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables();
```

As options são validadas na inicialização (`ValidateDataAnnotations` + `ValidateOnStart`). Se
faltar um valor obrigatório (ex.: `CampaignApi:BaseUrl`, `Jwt:Authority`), o app não sobe e o erro
aponta a chave.

## Repositório de config

`company-sample-service-config` guarda, por ambiente:

| Arquivo | Conteúdo |
| --- | --- |
| `environments/dsv.yaml`, `prd.yaml` | infraestrutura: chart, réplicas, recursos, probes, `secrets.path` |
| `environments/appsettings.dsv.json`, `appsettings.prd.json` | configuração da aplicação, no formato do `appsettings` |

Um segredo nunca tem valor no JSON, só a referência ao Infisical:

```json
{
  "ConnectionStrings": {
    "Default": "infisical:ConnectionStrings__Default"
  }
}
```

- `"infisical:<Chave>"`: chave na pasta do app (`/apps/company-sample-service`);
- `"infisical:/apps/company-sample-service/<subpasta>#<Chave>"`: chave numa subpasta.

O chart remove as referências do JSON, monta o restante em `/app/config/appsettings.json` e cria
uma variável de ambiente por referência (`ConnectionStrings__Default`), vinda do Secret sincronizado
do Infisical. Chave inexistente no Infisical: o pod não sobe.

A fatia de exemplo não usa segredos: `CampaignApi` e `Jwt` (Authority e Audience) são valores
públicos e ficam direto no JSON de cada ambiente.

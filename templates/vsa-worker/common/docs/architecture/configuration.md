# Configuração e segredos

## Ordem de leitura

1. `appsettings.json` — estrutura e valores comuns, **sem segredo e sem endereço de ambiente**;
2. `appsettings.<Ambiente>.json` — só local (`Development`, `Docker`, `Test`); `Development` e `Test` não vão para a imagem;
3. `config/appsettings.json` — montado pelo chart a partir do repositório de config;
4. variáveis de ambiente — segredos do Infisical; **sempre vencem** o JSON.

As options são validadas na inicialização (`ValidateOnStart`). Sem `KafkaSettings:BootstrapServers`,
por exemplo, o worker não sobe e o erro aponta a chave.

## Repositório de config

`company-sample-service-config` guarda `environments/<amb>.yaml` (infra) e
`environments/appsettings.<amb>.json` (aplicação). Um segredo nunca tem valor no JSON, só a
referência ao Infisical:

```json
{
  "KafkaSettings": {
    "BootstrapServers": "",
    "SecurityProtocol": "SaslSsl",
    "SaslMechanism": "ScramSha512",
    "SaslUsername": "infisical:KafkaSettings__SaslUsername",
    "SaslPassword": "infisical:KafkaSettings__SaslPassword"
  }
}
```

- `"infisical:<Chave>"`: chave na pasta do app (`/apps/company-sample-service`);
- `"infisical:/apps/company-sample-service/<subpasta>#<Chave>"`: chave numa subpasta.

O chart monta o JSON sem as referências em `/app/config/appsettings.json` e cria uma variável de
ambiente por referência (`KafkaSettings__SaslPassword`). Chave inexistente no Infisical: o pod não sobe.

## Antes do primeiro deploy

O repositório de config nasce com `KafkaSettings:BootstrapServers` vazio e com as credenciais SASL
apontando para o Infisical. Antes de ligar o ambiente:

1. preencha `BootstrapServers` em `environments/appsettings.<amb>.json`;
2. cadastre `KafkaSettings__SaslUsername` e `KafkaSettings__SaslPassword` em `/apps/company-sample-service` no Infisical;
3. se o broker não usar SASL, remova `SecurityProtocol`, `SaslMechanism`, `SaslUsername` e `SaslPassword` do JSON.

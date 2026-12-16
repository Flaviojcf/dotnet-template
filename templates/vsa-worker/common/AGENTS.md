# AGENTS.md — Worker .NET com Vertical Slice Architecture

Diretrizes para agentes de desenvolvimento e para revisão de PRs deste worker. O código é
organizado por **fatias verticais**: cada evento consumido tem a própria pasta em
`Application/Features/<Evento>`, com consumidor (ponto de entrada), use case e logs. O exemplo
gerado é a fatia `Features/SampleEvent`, que consome o tópico Kafka `sample-event`.

**MUST** indica regra obrigatória. **Exceção** indica o único desvio permitido. Os exemplos
completos ficam em [`docs/`](docs/index.md):

| Assunto                 | Exemplos                                                  |
| ----------------------- | --------------------------------------------------------- |
| Fatias e projetos       | [slices.md](docs/architecture/slices.md)                  |
| Saúde do worker         | [health.md](docs/architecture/health.md)                  |
| Logs estruturados       | [logging.md](docs/architecture/logging.md)                |
| Configuração e segredos | [configuration.md](docs/architecture/configuration.md)    |
| Testes                  | [testing.md](docs/architecture/testing.md)                |

## 1. Projetos e dependências

```text
Worker ───► Application
   │            ├── Features/<Evento>/      (consumidor, use case, logs)
   │            └── Common/Kafka, Services  (base do consumidor, fábrica, monitor, integrações)
   └── Program.cs, /health (Kestrel), DependencyInjection
CodeStyle.Analyzers ─► analyzer da casa (FJC0001), ligado a todos os projetos pelo Directory.Build.props
```

- **MUST** O worker expõe **só** `/health` (porta 8080 no container), usado pelas probes do cluster. Nenhum outro endpoint.
- **MUST** Lógica de negócio no use case da fatia; o consumidor só desserializa, cria o escopo e chama o use case.
- **MUST** Um escopo de DI por mensagem (`IServiceScopeFactory`); singletons nunca capturam serviços Scoped.
- **MUST NOT** criar projetos ou abstrações genéricas sem necessidade concreta.

## 2. Consumidores Kafka

- **MUST** Todo consumidor herda de `BaseKafkaConsumer<TEvent>`: commit manual **depois** do processamento, mensagem inválida registrada e descartada (commit), erro de consumo registrado sem derrubar o loop.
- **MUST** O consumidor é criado por `IKafkaConsumerFactory` (testável sem broker).
- **MUST** Cada poll alimenta o `KafkaConsumerMonitor`; consumidor parado ou sem poll dentro de `KafkaSettings:HeartbeatTimeoutSeconds` deixa `/health` unhealthy e o pod é reiniciado.
- **MUST** Processamento idempotente: a mesma mensagem pode chegar de novo após uma reinicialização.
- Exceção não tratada no use case derruba o host (comportamento padrão do .NET); o pod reinicia e a mensagem não confirmada é reprocessada.

## 3. Use case

- **MUST** Um use case por ação, com um único método público `ExecuteAsync(..., CancellationToken cancellationToken)`.
- **MUST** Validar a entrada antes de qualquer efeito; evento inválido é rejeitado com log de `ErrorCode` e `Reason`.
- **MUST** Options com `ValidateDataAnnotations()`/`Validate` e `ValidateOnStart()`: faltou configuração ou segredo, o worker não sobe.

## 4. Logs estruturados

- **MUST** Logs em classes `internal static partial class <Classe>Logs` com `[LoggerMessage]` e `[ExcludeFromCodeCoverage]`, no diretório da classe que loga: consumidor (entrada), use case e infra (Kafka, integrações).
- **MUST** Nada de `logger.LogInformation("...")` direto: o build falha (`CA1848` como erro).
- **MUST** Templates constantes com propriedades estruturadas (`{EventId}`, `{Topic}`, `{Offset}`); `EventId` único em cada classe.
- **MUST NOT** registrar destinatários, e-mails, senhas, tokens ou o corpo das mensagens.

## 5. Estilo de código

- **MUST** Linha em branco entre statements do mesmo bloco (regra **FJC0001**, erro de build); `dotnet format analyzers --diagnostics FJC0001` corrige.
- **MUST** Métodos, construtores e funções locais com corpo em bloco; propriedades com `=>` (`.editorconfig`).
- **MUST** `if` explícito, chaves em todo bloco, early return, nomes completos (`cancellationToken`).
- **MUST** Build com 0 avisos.

## 6. Configuração

- **MUST** `appsettings.json` sem segredo nem endereço de ambiente; valores locais em `appsettings.Development.json`.
- **MUST** Em dsv/prd a configuração vem de `environments/appsettings.<amb>.json` do repositório `<serviço>-config`, montada em `config/appsettings.json`; segredos como `"infisical:<Chave>"`, entregues por variável de ambiente, que sempre vence o JSON.

## 7. Testes

| Projeto         | Escopo                                                                   |
| --------------- | ------------------------------------------------------------------------ |
| UnitTests       | Use cases, consumidores (com consumidor Kafka em memória), fábrica, monitor, health check e o analyzer FJC0001 |
| IntegratedTests | O host inteiro em memória (`WebApplicationFactory`): mensagem publicada → use case → integração, e `/health` |

- **MUST** Nome `Given_<Contexto>_When_<Ação>_Then_<Resultado>`; Arrange / Act / Assert.
- **MUST** Sem broker real nos testes: o broker é substituído por `IKafkaConsumerFactory` em memória.
- **MUST** Cobertura de linhas ≥ 80% (unit + integrated), verificada no CI.

## 8. Git e CI

- **MUST** Branch com prefixo `feat/`, `fix/`, `chore/`, `docs/`, `refactor/` ou `test/`; Conventional Commits.
- O CI (`Flaviojcf/flaviojcf-pipelines`, `@main`) compila, roda os testes, mede cobertura, faz varreduras e valida a imagem Docker.

## 9. Checklist de PR

- [ ] Fatia nova em `Features/<Evento>/` com consumidor, use case e logs; registrada no DI.
- [ ] Consumidor herda de `BaseKafkaConsumer<TEvent>`; processamento idempotente.
- [ ] Nenhum endpoint além de `/health`.
- [ ] Logs `[LoggerMessage]` sem dados sensíveis.
- [ ] Nenhum segredo no `appsettings.json`.
- [ ] Testes unitários e integrados; build, testes e cobertura verdes.

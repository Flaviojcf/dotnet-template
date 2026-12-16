# Testes

| Projeto | Escopo | Bordas substituídas |
| --- | --- | --- |
| `tests/Company.SampleService.UnitTests` | use case, consumidor (commit, mensagem inválida, erro de consumo, parada), fábrica Kafka, monitor, health check e o analyzer FJC0001 | consumidor Kafka em memória (`FakeKafkaConsumer`), relógio manual |
| `tests/Company.SampleService.IntegratedTests` | o host inteiro em memória (`WebApplicationFactory<Program>`): mensagem publicada → use case → integração; `/health` e ausência de outros endpoints | broker (`InMemoryKafka`) e integração de saída (`RecordingNotificationService`) |

- Nome: `Given_<Contexto>_When_<Ação>_Then_<Resultado>`; corpo em Arrange / Act / Assert.
- Nenhum teste depende de broker, Docker ou rede.
- O CI roda os dois projetos e exige cobertura de linhas ≥ 80%.

```bash
dotnet test -c Release
```

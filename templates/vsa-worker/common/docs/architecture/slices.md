# Fatias e projetos

```text
src/Company.SampleService.Application/
├── Common/
│   ├── Kafka/
│   │   ├── BaseKafkaConsumer.cs        # loop de consumo, commit manual, heartbeat
│   │   ├── IKafkaConsumerFactory.cs
│   │   ├── KafkaConsumerFactory.cs     # ConsumerConfig a partir de KafkaSettings (SASL opcional)
│   │   └── KafkaConsumerMonitor.cs     # estado e último poll de cada consumidor
│   ├── Services/                       # integrações de saída (ex.: notificação)
│   └── Settings/KafkaSettings.cs       # validadas na inicialização
└── Features/SampleEvent/
    ├── SampleEvent.cs                  # contrato da mensagem
    ├── SampleEventConsumer.cs          # ponto de entrada da fatia
    ├── SampleEventConsumerLogs.cs
    ├── IProcessSampleEventUseCase.cs
    ├── ProcessSampleEventUseCase.cs
    └── ProcessSampleEventUseCaseLogs.cs
```

## Criar uma fatia nova

1. Crie `Features/<Evento>/` com o contrato da mensagem, o use case e a interface.
2. Crie `<Evento>Consumer : BaseKafkaConsumer<TEvento>`, que só abre um escopo e chama o use case.
3. Adicione o tópico em `KafkaSettings:Topics` e registre use case (Scoped) e consumidor (`AddHostedService`) no `DependencyInjection`.
4. Escreva os testes unitários (use case e consumidor com `FakeKafkaConsumer`) e o integrado (mensagem publicada → efeito).

## Consumidor

```csharp
protected override async Task ProcessEventAsync(SampleEvent @event, CancellationToken cancellationToken)
{
    _logger.LogSampleEventReceived(@event.Id);

    await using var scope = _scopeFactory.CreateAsyncScope();

    var useCase = scope.ServiceProvider.GetRequiredService<IProcessSampleEventUseCase>();

    var processed = await useCase.ExecuteAsync(@event, cancellationToken);

    _logger.LogSampleEventHandled(@event.Id, processed);
}
```

## Estilo e analyzer da casa

`src/Company.SampleService.CodeStyle.Analyzers` implementa a regra **FJC0001** e o code fix; o
`Directory.Build.props` liga o analyzer a todos os projetos:

```bash
dotnet format analyzers Company.SampleService.slnx --diagnostics FJC0001
```

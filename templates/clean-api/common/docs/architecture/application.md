# Application

Regras na seção 4 do `AGENTS.md`, na raiz do repositório. A Application referencia só o Domain
(e pacotes como FluentValidation e `Microsoft.Extensions.Logging.Abstractions`). O código abaixo
é o mesmo de `src/Company.SampleService.Application`.

```text
Company.SampleService.Application/
├── Abstractions/
│   ├── Authentication/          # gerado com --useAuth
│   ├── ExternalServices/
│   │   └── IExternalQuoteClient.cs
│   └── Messaging/
│       └── IMessagePublisher.cs
├── DependencyInjection/
│   └── DependencyInjection.cs
├── Messaging/
│   └── NullMessagePublisher.cs  # padrão quando o Kafka está desligado
├── Settings/
│   └── JwtSettings.cs           # gerado com --useAuth
└── UseCases/
    ├── ExternalQuotes/
    │   └── GetZenQuote/
    │       ├── GetZenQuoteResponse.cs
    │       ├── GetZenQuoteUseCase.cs
    │       ├── GetZenQuoteUseCaseLogs.cs
    │       └── IGetZenQuoteUseCase.cs
    └── Items/
        ├── CreateItem/
        │   ├── CreateItemRequest.cs
        │   ├── CreateItemRequestValidator.cs   # gerado com --useFluentValidation
        │   ├── CreateItemResponse.cs
        │   ├── CreateItemUseCase.cs
        │   ├── CreateItemUseCaseLogs.cs
        │   ├── ICreateItemUseCase.cs
        │   └── ItemCreatedMessage.cs
        └── GetItemById/
            ├── GetItemByIdRequest.cs
            ├── GetItemByIdResponse.cs
            ├── GetItemByIdUseCase.cs
            ├── GetItemByIdUseCaseLogs.cs
            └── IGetItemByIdUseCase.cs
```

Uma pasta por ação, com Request, Response, validator (quando há regra de entrada), interface,
use case e logs. Não há MediatR nem `ICommand`/`IQuery`: o controller chama a interface do
use case diretamente.

## Request, Response e validator

```csharp
namespace Company.SampleService.Application.UseCases.Items.CreateItem;

public sealed record CreateItemRequest(string Name, decimal Price);
```

```csharp
namespace Company.SampleService.Application.UseCases.Items.CreateItem;

public sealed record CreateItemResponse(Guid Id, string Name, decimal Price, DateTime CreatedAt);
```

O validator protege só a **entrada**; as invariantes continuam em `Item.Create`.

```csharp
using FluentValidation;

namespace Company.SampleService.Application.UseCases.Items.CreateItem;

public sealed class CreateItemRequestValidator : AbstractValidator<CreateItemRequest>
{
    public CreateItemRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(120);

        RuleFor(x => x.Price)
            .GreaterThan(0);
    }
}
```

`GetItemById` não tem validator: o `Guid` da rota já chega tipado e não há regra de entrada.
Ação sem entrada (como `GetZenQuote`) não tem Request: `ExecuteAsync` recebe só o
`CancellationToken`.

## Interface e use case

Um único método público, `ExecuteAsync`, que devolve `Result<TResponse>`. O use case executa o
validator antes de qualquer operação, registra a rejeição com `ErrorCode` e `Reason` e propaga o
`CancellationToken`.

```csharp
namespace Company.SampleService.Application.UseCases.Items.CreateItem;

public interface ICreateItemUseCase
{
    Task<Result<CreateItemResponse>> ExecuteAsync(CreateItemRequest request, CancellationToken cancellationToken);
}
```

```csharp
using Company.SampleService.Application.Abstractions.Messaging;
using Company.SampleService.Domain;
using Company.SampleService.Domain.Abstractions;
using Company.SampleService.Domain.Items;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.Items.CreateItem;

public sealed class CreateItemUseCase : ICreateItemUseCase
{
    private const string InvalidRequestCode = "Item.InvalidRequest";

    private readonly IValidator<CreateItemRequest> _validator;
    private readonly IItemRepository _itemRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<CreateItemUseCase> _logger;

    // construtor recebe as dependências acima

    public async Task<Result<CreateItemResponse>> ExecuteAsync(CreateItemRequest request, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);

        if (!validation.IsValid)
        {
            var reason = validation.Errors[0].ErrorMessage;

            _logger.LogCreateItemRejected(InvalidRequestCode, reason);

            return Error.Validation(InvalidRequestCode, reason);
        }

        if (await _itemRepository.ExistsByNameAsync(request.Name, cancellationToken))
        {
            _logger.LogCreateItemRejected(ItemErrors.AlreadyExists.Code, ItemErrors.AlreadyExists.Message);

            return ItemErrors.AlreadyExists;
        }

        var itemResult = Item.Create(request.Name, request.Price);

        if (itemResult.IsFailure)
        {
            _logger.LogCreateItemRejected(itemResult.Error.Code, itemResult.Error.Message);

            return itemResult.Error;
        }

        var item = itemResult.Value;

        await _itemRepository.AddAsync(item, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _messagePublisher.PublishAsync(
            new ItemCreatedMessage(item.Id, item.Name, item.Price, item.CreatedAt),
            cancellationToken);

        _logger.LogItemCreated(item.Id);

        return new CreateItemResponse(item.Id, item.Name, item.Price, item.CreatedAt);
    }
}
```

Sem `--useFluentValidation`, o validator e o primeiro bloco não são gerados.

## Logs do use case

Uma classe `<UseCase>Logs` na pasta da ação, no formato descrito em
[Logs estruturados](logging.md). O use case não recebe `TraceId`: ele vem do `Activity` da
requisição.

```csharp
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.Items.CreateItem;

[ExcludeFromCodeCoverage]
internal static partial class CreateItemUseCaseLogs
{
    [LoggerMessage(LogLevel.Information, "Item {ItemId} created.")]
    public static partial void LogItemCreated(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Warning, "Create item rejected with error code {ErrorCode} and reason {Reason}.")]
    public static partial void LogCreateItemRejected(this ILogger logger, string errorCode, string reason);
}
```

## Mensagens (eventos de integração)

O contrato da mensagem fica na pasta da ação que a produz (`ItemCreatedMessage`), sem projeto
separado de mensagens. A Application conhece só a abstração `IMessagePublisher`; a
implementação padrão (`NullMessagePublisher`) descarta a mensagem e, com `--useKafka`, o
`Infrastructure.Kafka` registra o `KafkaMessagePublisher` no lugar dela.

```csharp
namespace Company.SampleService.Application.UseCases.Items.CreateItem;

/// <summary>Integration event published after an item is created.</summary>
public sealed record ItemCreatedMessage(Guid Id, string Name, decimal Price, DateTime CreatedAt);
```

```csharp
namespace Company.SampleService.Application.Abstractions.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default);
}
```

## Serviço externo

O contrato do serviço externo é da Application e devolve `Result`: falha de rede ou status de
erro do provedor chega ao use case como `Error` (`ErrorType.Unavailable`, convertido em 503),
nunca como exceção do Refit.

```csharp
using Company.SampleService.Domain;

namespace Company.SampleService.Application.Abstractions.ExternalServices;

public interface IExternalQuoteClient
{
    Task<Result<string>> GetZenAsync(CancellationToken cancellationToken);
}
```

```csharp
public async Task<Result<GetZenQuoteResponse>> ExecuteAsync(CancellationToken cancellationToken)
{
    var quoteResult = await _externalQuoteClient.GetZenAsync(cancellationToken);

    if (quoteResult.IsFailure)
    {
        _logger.LogGetZenQuoteRejected(quoteResult.Error.Code, quoteResult.Error.Message);

        return quoteResult.Error;
    }

    _logger.LogZenQuoteRetrieved(quoteResult.Value.Length);

    return new GetZenQuoteResponse(quoteResult.Value);
}
```

## DependencyInjection

Use cases são `Scoped`. Validators são registrados por assembly.

```csharp
public static IServiceCollection AddApplication(this IServiceCollection services)
{
    services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

    services.AddScoped<ICreateItemUseCase, CreateItemUseCase>();

    services.AddScoped<IGetItemByIdUseCase, GetItemByIdUseCase>();

    services.AddScoped<IGetZenQuoteUseCase, GetZenQuoteUseCase>();

    services.AddScoped<IMessagePublisher, NullMessagePublisher>();

    return services;
}
```

## Ao criar uma nova ação

1. Pasta `UseCases/<Feature>/<Ação>/` com Request, Response, validator (se houver regra),
   `I<Ação>UseCase`, `<Ação>UseCase` e `<Ação>UseCaseLogs`.
2. Registre a interface em `DependencyInjection.cs` como `Scoped`.
3. Testes unitários em `tests/Company.SampleService.UnitTests/Application/UseCases/<Feature>/<Ação>/`.

# Domain

Regras na seção 3 do `AGENTS.md`, na raiz do repositório. O exemplo gerado pelo template é a feature `Items`; o código abaixo é o mesmo que está em
`src/Company.SampleService.Domain`.

```text
Company.SampleService.Domain/
├── Abstractions/
│   └── IUnitOfWork.cs
├── Items/
│   ├── IItemRepository.cs
│   ├── Item.cs
│   └── ItemErrors.cs
└── Results/
    ├── Error.cs
    ├── ErrorType.cs
    └── Result.cs
```

O Domain não referencia nenhum outro projeto nem pacote de infraestrutura e não registra logs:
quem chama (use case) registra o resultado.

## Result e Error

Falhas previstas viajam como `Error` tipado dentro de `Result<T>`; exceção fica para o
inesperado. O `ErrorType` decide o status HTTP na WebApi (ver [WebApi](webapi.md#conversao-de-erros)).

```csharp
namespace Company.SampleService.Domain;

public enum ErrorType
{
    Failure,
    Validation,
    NotFound,
    Conflict,
    Unavailable
}
```

```csharp
namespace Company.SampleService.Domain;

public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);

    public static Error Failure(string code, string message)
    {
        return new(code, message, ErrorType.Failure);
    }

    public static Error Validation(string code, string message)
    {
        return new(code, message, ErrorType.Validation);
    }

    public static Error NotFound(string code, string message)
    {
        return new(code, message, ErrorType.NotFound);
    }

    public static Error Conflict(string code, string message)
    {
        return new(code, message, ErrorType.Conflict);
    }

    public static Error Unavailable(string code, string message)
    {
        return new(code, message, ErrorType.Unavailable);
    }
}
```

`Result<TValue>` é uma `struct` com conversão implícita de valor e de `Error`, o que permite
`return item;` e `return ItemErrors.NotFound;` no mesmo método:

```csharp
namespace Company.SampleService.Domain;

public readonly struct Result<TValue>
{
    private readonly TValue? _value;
    private readonly Error? _error;

    // construtores privados para sucesso e falha

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access Value of a failed Result.");

    public Error Error => IsFailure
        ? _error!
        : throw new InvalidOperationException("Cannot access Error of a successful Result.");

    public static implicit operator Result<TValue>(TValue value) => Success(value);
    public static implicit operator Result<TValue>(Error error) => Failure(error);
}
```

Quando surgir uma operação sem valor de retorno (ex.: excluir), crie um `Result` não genérico no
mesmo arquivo; a WebApi converte o sucesso em 204.

## Entidade com criação validada e estado protegido

Construtor privado, fábrica `Create` que devolve `Result<Item>` e setters privados. O construtor
sem parâmetros existe só para o EF Core e o driver do MongoDB.

```csharp
namespace Company.SampleService.Domain.Items;

public sealed class Item
{
    private Item()
    {
    }

    private Item(Guid id, string name, decimal price, DateTime createdAt)
    {
        Id = id;

        Name = name;

        Price = price;

        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static Result<Item> Create(string name, decimal price)
    {
        var normalizedName = name?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return ItemErrors.NameRequired;
        }

        if (price <= 0)
        {
            return ItemErrors.InvalidPrice;
        }

        return new Item(Guid.NewGuid(), normalizedName, price, DateTime.UtcNow);
    }
}
```

## Erros da entidade

Os erros previstos de uma entidade ficam num único lugar, ao lado dela. Use cases e testes
comparam com essas instâncias (`result.Error.Should().Be(ItemErrors.NotFound)`).

```csharp
namespace Company.SampleService.Domain.Items;

public static class ItemErrors
{
    public static readonly Error NameRequired = Error.Validation("Item.NameRequired", "Item name is required.");

    public static readonly Error InvalidPrice = Error.Validation("Item.InvalidPrice", "Item price must be greater than zero.");

    public static readonly Error AlreadyExists = Error.Conflict("Item.AlreadyExists", "An item with the same name already exists.");

    public static readonly Error NotFound = Error.NotFound("Item.NotFound", "Item not found.");
}
```

## Repositório e unidade de trabalho

Métodos específicos, sem `IQueryable`, `DbSet` ou tipos de Request/Response da Application.
Cada provider de banco (`Infrastructure.SqlServer`, `Infrastructure.PostgreSql`,
`Infrastructure.MongoDb`) traz a sua implementação.

```csharp
namespace Company.SampleService.Domain.Items;

public interface IItemRepository
{
    Task AddAsync(Item item, CancellationToken cancellationToken = default);
    Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);
}
```

```csharp
namespace Company.SampleService.Domain.Abstractions;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

## Ao criar uma nova entidade

1. Pasta própria em `Domain/<Entidades>/` com a entidade, `<Entidade>Errors` e
   `I<Entidade>Repository`.
2. Value objects e enums só quando carregam regra própria e ficam na pasta da entidade.
3. Paginação e filtros entram no repositório como tipos do Domain (ex.: `ItemFilter`,
   `ItemPage`), nunca como `IQueryable`.

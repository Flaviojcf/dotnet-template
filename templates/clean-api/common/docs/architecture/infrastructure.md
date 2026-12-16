# Infrastructure

Regras na seção 5 do `AGENTS.md`, na raiz do repositório. Um projeto por contexto externo,
cada um com o próprio `DependencyInjection/DependencyInjection.cs`. Os projetos
`Infrastructure.*` não se referenciam entre si.

| Projeto | Gerado com | Implementa |
|---|---|---|
| `Company.SampleService.Infrastructure.Http` | sempre | `IExternalQuoteClient` (Refit + Polly) |
| `Company.SampleService.Infrastructure.SqlServer` | `--useSqlServer` (padrão) | `IItemRepository`, `IUnitOfWork` (EF Core) |
| `Company.SampleService.Infrastructure.PostgreSql` | `--usePostgreSql` | `IItemRepository`, `IUnitOfWork` (EF Core) |
| `Company.SampleService.Infrastructure.MongoDb` | `--useMongoDB` | `IItemRepository`, `IUnitOfWork` (MongoDB.Driver) |
| `Company.SampleService.Infrastructure.Kafka` | `--useKafka` | `IMessagePublisher` (Confluent.Kafka) |
| `Company.SampleService.Infrastructure.Auth` | `--useAuth` (padrão) | JWT Bearer, BCrypt, usuário logado |

```text
Company.SampleService.Infrastructure.SqlServer/
├── DependencyInjection/
│   └── DependencyInjection.cs
├── Migrations/
├── Persistence/
│   ├── CleanApiDbContext.cs
│   ├── Configurations/
│   │   └── ItemConfiguration.cs
│   └── Repositories/
│       ├── ItemRepository.cs
│       └── ItemRepositoryLogs.cs
└── Settings/
    └── SqlServerConnectionStrings.cs
```

## Configuração validada na inicialização

Cada projeto registra as próprias options com `ValidateOnStart()`. Se faltar um segredo
(connection string, chave JWT, servidores do Kafka), a aplicação não sobe e o erro diz qual
chave falta. Os valores vêm do `appsettings` e das variáveis de ambiente; veja
[Configuração](../configuration.md).

```csharp
namespace Company.SampleService.Infrastructure.SqlServer.Settings;

public sealed class SqlServerConnectionStrings
{
    public const string SectionName = "ConnectionStrings";

    public string SqlServer { get; set; } = string.Empty;
}
```

```csharp
public static IServiceCollection AddSqlServerInfrastructure(this IServiceCollection services, IConfiguration configuration)
{
    services.AddOptions<SqlServerConnectionStrings>()
        .Bind(configuration.GetSection(SqlServerConnectionStrings.SectionName))
        .Validate(connectionStrings => !string.IsNullOrWhiteSpace(connectionStrings.SqlServer), "ConnectionStrings:SqlServer must be configured.")
        .ValidateOnStart();

    services.AddDbContext<CleanApiDbContext>((serviceProvider, options) =>
        options.UseSqlServer(serviceProvider.GetRequiredService<IOptions<SqlServerConnectionStrings>>().Value.SqlServer));

    services.AddScoped<IItemRepository, ItemRepository>();

    services.AddScoped<IUnitOfWork>(serviceProvider => serviceProvider.GetRequiredService<CleanApiDbContext>());

    services.AddHealthChecks().AddDbContextCheck<CleanApiDbContext>("sqlserver");

    return services;
}
```

O PostgreSQL segue o mesmo formato (`ConnectionStrings:PostgreSql`, `UseNpgsql`). O MongoDB
valida `MongoDb:ConnectionString` e `MongoDb:DatabaseName`; o Kafka, `KafkaSettings:BootstrapServers`
e `KafkaSettings:TopicName`; o Auth, `JwtSettings:SecretKey` (mínimo de 32 bytes), `Issuer` e
`Audience`.

## DbContext e configuração da entidade

O `DbContext` implementa `IUnitOfWork` e aplica as configurações do assembly. Um
`IEntityTypeConfiguration<T>` por entidade concentra tabela, chaves, índices e restrições.

```csharp
public sealed class CleanApiDbContext : DbContext, IUnitOfWork
{
    public CleanApiDbContext(DbContextOptions<CleanApiDbContext> options) : base(options)
    {
    }

    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CleanApiDbContext).Assembly);
    }
}
```

```csharp
public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("Items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();

        builder.Property(x => x.Price).HasColumnType("decimal(18,2)");

        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasIndex(x => x.Name).IsUnique();
    }
}
```

Migrations ficam no projeto do respectivo banco:

```bash
dotnet ef migrations add InitialCreate \
  --project src/Company.SampleService.Infrastructure.SqlServer \
  --startup-project src/Company.SampleService.WebApi
```

## Repositório com logs

O repositório registra a operação e o resultado técnico em `Debug` (sem dados pessoais). Filtro,
ordenação e paginação são executados no banco.

```csharp
public sealed class ItemRepository : IItemRepository
{
    private readonly CleanApiDbContext _dbContext;
    private readonly ILogger<ItemRepository> _logger;

    // construtor recebe as dependências acima

    public async Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.Items.AsNoTracking().FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        _logger.LogItemLookedUp(id, item is not null);

        return item;
    }
}
```

```csharp
[ExcludeFromCodeCoverage]
internal static partial class ItemRepositoryLogs
{
    [LoggerMessage(LogLevel.Debug, "Item {ItemId} staged for insert in SqlServer.")]
    public static partial void LogItemStaged(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Debug, "Item {ItemId} looked up in SqlServer with found {Found}.")]
    public static partial void LogItemLookedUp(this ILogger logger, Guid itemId, bool found);

    [LoggerMessage(LogLevel.Debug, "Item name checked in SqlServer with exists {Exists}.")]
    public static partial void LogItemNameChecked(this ILogger logger, bool exists);
}
```

## Cliente HTTP com Refit

A interface Refit e o adaptador são `internal`. O adaptador implementa o contrato da
Application e traduz `ApiException`, `HttpRequestException` e timeout em `Result`, registrando
status e duração. Retentativas (Polly) e timeout vêm de `ExternalQuote` no appsettings.

```csharp
internal interface IGitHubZenApi
{
    [Get("/zen")]
    Task<string> GetZenAsync(CancellationToken cancellationToken);
}
```

```csharp
internal sealed class ExternalQuoteClient : IExternalQuoteClient
{
    private static readonly Error Unavailable = Error.Unavailable("ExternalQuote.Unavailable", "The external quote service is unavailable.");

    private readonly IGitHubZenApi _api;
    private readonly ILogger<ExternalQuoteClient> _logger;

    // construtor recebe as dependências acima

    public async Task<Result<string>> GetZenAsync(CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            var quote = await _api.GetZenAsync(cancellationToken);

            _logger.LogZenQuoteReceived(Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

            return quote;
        }
        catch (ApiException exception)
        {
            _logger.LogZenQuoteFailed((int)exception.StatusCode, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, exception);

            return Unavailable;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogZenQuoteUnreachable(Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, exception);

            return Unavailable;
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogZenQuoteUnreachable(Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, exception);

            return Unavailable;
        }
    }
}
```

O projeto referencia `Refit.HttpClientFactory` **e** `Refit.Reflection` (mesma versão): no Refit 16,
`AddRefitClient` precisa do construtor de requisições por reflexão para interfaces que o gerador
não resolve inline. Sem o pacote, a chamada falha em runtime com `NotSupportedException`, e só um
teste que passa pelo `AddRefitClient` real pega o erro (ver [Testes](testing.md)).

```csharp
services.AddRefitClient<IGitHubZenApi>()
    .ConfigureHttpClient(ConfigureExternalQuoteClient)
    .AddPolicyHandler((serviceProvider, _) => CreateExternalQuoteRetryPolicy(serviceProvider));

services.AddScoped<IExternalQuoteClient, ExternalQuoteClient>();
```

## Mensageria (Kafka)

`KafkaMessagePublisher` é `Singleton` e mantém um único producer. Sucesso registra tópico,
partição e offset; falha registra o código e o motivo do Kafka e relança a exceção, que é
registrada uma única vez pelo middleware global.

```csharp
public async Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
{
    var messageType = typeof(TMessage).Name;

    var payload = JsonSerializer.Serialize(message);

    try
    {
        var delivery = await _producer.ProduceAsync(_settings.TopicName, new Message<Null, string> { Value = payload }, cancellationToken);

        _logger.LogMessagePublished(messageType, delivery.Topic, delivery.Partition.Value, delivery.Offset.Value);
    }
    catch (ProduceException<Null, string> exception)
    {
        _logger.LogMessagePublishFailed(messageType, _settings.TopicName, exception.Error.Code.ToString(), exception.Error.Reason);

        throw;
    }
}
```

## Composição no Program.cs

O `Program.cs` só encadeia os métodos de extensão de cada projeto; a WebApi referencia a
Infrastructure apenas para compor a DI.

```csharp
builder.Services.AddWebApi(builder.Configuration);

builder.Services.AddApplication();

builder.Services.AddHttpInfrastructure(builder.Configuration);

builder.Services.AddSqlServerInfrastructure(builder.Configuration);

builder.Services.AddAuthInfrastructure(builder.Configuration);
```

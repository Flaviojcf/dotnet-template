# Testes

Regras na seção 9 do `AGENTS.md`, na raiz do repositório.

| Projeto | Escopo | Infra |
|---|---|---|
| `Company.SampleService.UnitTests` | Entidades, use cases, comportamento isolável da infra (cliente HTTP, JWT) e o analyzer de estilo (FJC0001) | Nenhum banco, container ou rede |
| `Company.SampleService.IntegratedTests` | Um endpoint por vez, pelo pipeline HTTP real (`WebApplicationFactory`); e os adapters de infraestrutura (repositórios, publisher do Kafka) contra o serviço real | Endpoints: dublês. Adapters: banco e broker em Testcontainers (exige Docker) |
| `Company.SampleService.FunctionalTests` | Jornadas de negócio em Gherkin pt-BR (Reqnroll) | Dublês em memória |
| `Company.SampleService.CommonTestsUtilities` | Builders (Bogus) e dublês compartilhados | — |

Nome dos testes: `Given_<Contexto>_When_<Ação>_Then_<Resultado>`, corpo em Arrange / Act /
Assert e uma linha em branco entre instruções (regra FJC0001, que vale também para testes).

```text
tests/
├── Company.SampleService.CommonTestsUtilities/
│   ├── Builders/Items/
│   │   ├── CreateItemRequestBuilder.cs
│   │   └── ItemBuilder.cs
│   └── TestDoubles/
│       ├── FakeExternalQuoteClient.cs
│       ├── FakeMessagePublisher.cs
│       ├── FakeUnitOfWork.cs
│       └── InMemoryItemRepository.cs
├── Company.SampleService.UnitTests/
│   ├── Application/UseCases/
│   │   ├── ExternalQuotes/GetZenQuote/
│   │   └── Items/{CreateItem,GetItemById}/
│   ├── CodeStyle/StatementSpacingAnalyzerTests.cs
│   ├── Domain/Items/ItemTests.cs
│   └── Infrastructure/
│       ├── Auth/Authentication/AuthenticationServicesTests.cs   # --useAuth
│       └── Http/ExternalQuotes/ExternalQuoteClientTests.cs
├── Company.SampleService.IntegratedTests/
│   ├── Configurations/
│   │   ├── CustomWebApplicationFactory.cs
│   │   ├── RealExternalQuoteClientWebApplicationFactory.cs
│   │   └── StubHttpMessageHandler.cs
│   ├── Controllers/
│   │   ├── ExternalQuotesControllerTests.cs
│   │   ├── ExternalQuotesRefitClientTests.cs
│   │   └── ItemsControllerTests.cs
│   └── Infrastructure/                        # Testcontainers, um por provider ligado
│       ├── SqlServer/                         # --useSqlServer
│       ├── PostgreSql/                        # --usePostgreSql
│       ├── MongoDb/                           # --useMongoDB
│       └── Kafka/                             # --useKafka
└── Company.SampleService.FunctionalTests/
    ├── Features/CreateItem.feature
    └── Steps/Items/CreateItemStepDefinitions.cs
```

## Unitário — entidade

```csharp
[Fact]
public void Given_InvalidPrice_When_Create_Then_ShouldReturnValidationError()
{
    // Act
    var result = Item.Create("Notebook", 0);

    // Assert
    result.IsFailure.Should().BeTrue();

    result.Error.Should().Be(ItemErrors.InvalidPrice);
}
```

## Unitário — use case

Dublês reais em memória (sem mocks) e `NullLogger<T>` para os logs:

```csharp
public sealed class CreateItemUseCaseTests
{
    private readonly InMemoryItemRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeMessagePublisher _publisher = new();
    private readonly CreateItemUseCase _sut;

    public CreateItemUseCaseTests()
    {
        _sut = new CreateItemUseCase(
            new CreateItemRequestValidator(),
            _repository,
            _unitOfWork,
            _publisher,
            NullLogger<CreateItemUseCase>.Instance);
    }

    [Fact]
    public async Task Given_DuplicatedName_When_Execute_Then_ShouldReturnConflictError()
    {
        // Arrange
        var request = new CreateItemRequestBuilder().Build();

        await _repository.AddAsync(new ItemBuilder().Build(name: request.Name), CancellationToken.None);

        // Act
        var result = await _sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Should().Be(ItemErrors.AlreadyExists);

        _publisher.PublishedMessages.Should().BeEmpty();
    }
}
```

## Unitário — infraestrutura

O adaptador HTTP é testado com um stub da interface Refit (visível ao UnitTests por
`InternalsVisibleTo`), cobrindo sucesso, status de erro, rede indisponível e timeout:

```csharp
[Fact]
public async Task Given_UnreachableProvider_When_GetZen_Then_ShouldReturnUnavailable()
{
    // Arrange
    var sut = CreateClient(_ => throw new HttpRequestException("Connection refused."));

    // Act
    var result = await sut.GetZenAsync(CancellationToken.None);

    // Assert
    result.Error.Type.Should().Be(ErrorType.Unavailable);
}
```

## Integrado — endpoint

`CustomWebApplicationFactory` sobe a API no ambiente `Test`, informa valores de teste para as
options validadas na inicialização (`UseSetting`) e troca repositório, unidade de trabalho,
publisher e cliente externo por dublês. Nenhum teste depende de internet. A chave do JWT é gerada a
cada execução, para não haver chave literal no repositório (o gitleaks do CI acusaria).

```csharp
protected override void ConfigureWebHost(IWebHostBuilder builder)
{
    builder.UseEnvironment("Test");

    builder.UseSetting("ConnectionStrings:SqlServer", "Server=localhost;Database=integration_tests;Trusted_Connection=True;");

    builder.UseSetting("JwtSettings:SecretKey", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

    builder.ConfigureServices(ReplaceExternalDependencies);
}
```

```csharp
[Fact]
public async Task Given_UnavailableService_When_GetZenIsCalled_Then_ShouldReturnServiceUnavailable()
{
    // Arrange
    _factory.ExternalQuoteClient.IsUnavailable = true;

    // Act
    var response = await _client.GetAsync("/api/v1/externalquotes/zen");

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
}
```

`ExternalQuotesRefitClientTests` usa a `RealExternalQuoteClientWebApplicationFactory`, que mantém o
cliente Refit real (registrado por `AddRefitClient`) e troca só o handler HTTP primário por um
stub (`StubHttpMessageHandler`). Assim, erros de configuração do Refit ou do HttpClientFactory
aparecem no teste, sem chamar a internet.

## Integrado — adapters de infraestrutura (Testcontainers)

Cada provider ligado na geração traz, em `IntegratedTests/Infrastructure/<Provider>/`, uma
fixture que sobe o serviço real num container e registra a infraestrutura com o mesmo método de
extensão da API (`AddSqlServerInfrastructure`, `AddPostgreSqlInfrastructure`,
`AddMongoDbInfrastructure`, `AddKafkaInfrastructure`). Um projeto gerado sem um provider não tem
o teste nem o pacote `Testcontainers.*` dele.

| Provider | Imagem | O que os testes cobrem |
|---|---|---|
| SQL Server | `mcr.microsoft.com/mssql/server:2022-latest` | Repositório (gravar, buscar, existe por nome), índice único do nome e health check |
| PostgreSQL | `postgres:16` | Idem |
| MongoDB | `mongo:7` | Repositório, health check saudável e com servidor fora do ar |
| Kafka | `confluentinc/cp-kafka:7.5.0` | Mensagem publicada chega ao tópico (lida por um consumer) e erro do producer sobe |

No EF Core, a fixture aplica as migrations quando o projeto já tem alguma; antes disso, cria o
schema a partir do modelo (`EnsureCreated`). A fixture vive por classe de teste
(`IClassFixture`), e cada teste usa nomes e ids próprios, sem depender da ordem.

```csharp
[Fact]
public async Task Given_SavedItem_When_GetByIdAsync_Then_ShouldReturnThePersistedItem()
{
    // Arrange
    var item = BuildItem();

    await SaveAsync(item);

    await using var scope = _fixture.Services.CreateAsyncScope();

    var repository = scope.ServiceProvider.GetRequiredService<IItemRepository>();

    // Act
    var found = await repository.GetByIdAsync(item.Id, CancellationToken.None);

    // Assert
    found!.Name.Should().Be(item.Name);
}
```

Os testes precisam de Docker. Os runners `ubuntu-latest` do GitHub já têm; localmente, siga a
seção 10 do `AGENTS.md`.

## Funcional — jornada

```gherkin
Funcionalidade: Criar item

  Cenario: Criar item valido
    Dado que eu possuo uma requisicao valida de item
    Quando eu executar o caso de uso de criacao
    Entao o item deve ser criado com sucesso
```

## Analyzer de estilo

`CodeStyle/StatementSpacingAnalyzerTests.cs` garante que a regra FJC0001 acusa instruções
coladas e que o code fix insere a linha em branco. Veja [Estilo de código](code-style.md).

## Rodando

```bash
dotnet build -c Release   # 0 avisos: avisos são erros (TreatWarningsAsErrors)
dotnet test -c Release
```

No CI (`Flaviojcf/flaviojcf-pipelines`), unitários e integrados rodam com cobertura mínima de 80%. Os
repositórios e o publisher do Kafka entram nessa conta pelos testes com Testcontainers: ao criar
um adapter novo, acrescente o teste dele em `IntegratedTests/Infrastructure/`.

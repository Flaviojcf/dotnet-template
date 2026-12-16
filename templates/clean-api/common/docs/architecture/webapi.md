# WebApi

Regras na seção 6 do `AGENTS.md`, na raiz do repositório. Cada action faz três coisas:
**adapta a entrada HTTP → chama a interface do use case → converte o resultado em HTTP**.

```text
Company.SampleService.WebApi/
├── Controllers/v1/
│   ├── BaseApiController.cs
│   ├── ExternalQuotesController.cs
│   ├── ExternalQuotesControllerLogs.cs
│   ├── ItemsController.cs
│   └── ItemsControllerLogs.cs
├── DependencyInjection/
│   └── DependencyInjection.cs
├── Extensions/
│   └── ErrorExtensions.cs
├── Middlewares/
│   ├── GlobalExceptionMiddleware.cs
│   └── GlobalExceptionMiddlewareLogs.cs
├── Models/
│   └── ApiResponse.cs
├── Observability/
│   └── ObservabilityOptions.cs       # gerado com --useOpenTelemetry
├── Properties/
│   └── launchSettings.json           # dotnet run sobe em Development
├── appsettings.json                  # sem segredos
├── appsettings.Development.json      # valores só para desenvolvimento local
├── appsettings.Test.json             # usado pelos testes integrados
├── Dockerfile
└── Program.cs
```

## Controller

O use case chega **por action**, com `[FromServices]`; o construtor recebe só o que é comum a
todas as actions (o `ILogger<T>`). Todo parâmetro declara a origem (`[FromBody]`,
`[FromRoute]`, `[FromServices]`...), exceto o `CancellationToken`.

```csharp
public sealed class ItemsController : BaseApiController
{
    private readonly ILogger<ItemsController> _logger;

    public ItemsController(ILogger<ItemsController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateItemResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateItemRequest request,
        [FromServices] ICreateItemUseCase createItem,
        CancellationToken cancellationToken)
    {
        _logger.LogCreateItemReceived(request.Name, CurrentTraceId());

        var result = await createItem.ExecuteAsync(request, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogCreateItemFailed(result.Error.Code, result.Error.Type);

            return result.Error.ToActionResult();
        }

        _logger.LogCreateItemCompleted(result.Value.Id);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value.Id, version = "1" },
            ApiResponse<CreateItemResponse>.FromSuccess(result.Value));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<GetItemByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        [FromServices] IGetItemByIdUseCase getItemById,
        CancellationToken cancellationToken)
    {
        _logger.LogGetItemByIdReceived(id, CurrentTraceId());

        var result = await getItemById.ExecuteAsync(new GetItemByIdRequest(id), cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogGetItemByIdFailed(id, result.Error.Code, result.Error.Type);

            return result.Error.ToActionResult();
        }

        _logger.LogGetItemByIdCompleted(id);

        return Ok(ApiResponse<GetItemByIdResponse>.FromSuccess(result.Value));
    }
}
```

O `BaseApiController` define a rota versionada (`api/v{version}/[controller]` com
`--useSwagger`, `api/v1/[controller]` sem ele) e o `CurrentTraceId()`, usado nos logs de
entrada para correlacionar o fluxo inteiro.

## Logs do controller

```csharp
[ExcludeFromCodeCoverage]
internal static partial class ItemsControllerLogs
{
    [LoggerMessage(LogLevel.Information, "Create item request received for name {ItemName} with trace {TraceId}.")]
    public static partial void LogCreateItemReceived(this ILogger logger, string itemName, string traceId);

    [LoggerMessage(LogLevel.Information, "Create item request completed for item {ItemId}.")]
    public static partial void LogCreateItemCompleted(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Warning, "Create item request failed with error code {ErrorCode} and type {ErrorType}.")]
    public static partial void LogCreateItemFailed(this ILogger logger, string errorCode, ErrorType errorType);
}
```

## Conversão de erros

Centralizada em `ErrorExtensions.ToActionResult`, sempre com o envelope `ApiResponse<T>`:

| `ErrorType` | Status HTTP |
|---|---|
| `Validation` | 400 Bad Request |
| `NotFound` | 404 Not Found |
| `Conflict` | 409 Conflict |
| `Unavailable` | 503 Service Unavailable |
| `Failure` (e qualquer outro) | 500 Internal Server Error |

```csharp
public static IActionResult ToActionResult(this Error error)
{
    var body = ApiResponse<string>.FromFailure(error.Message);

    return error.Type switch
    {
        ErrorType.NotFound => new NotFoundObjectResult(body),
        ErrorType.Conflict => new ConflictObjectResult(body),
        ErrorType.Validation => new BadRequestObjectResult(body),
        ErrorType.Unavailable => new ObjectResult(body) { StatusCode = StatusCodes.Status503ServiceUnavailable },
        _ => new ObjectResult(body) { StatusCode = StatusCodes.Status500InternalServerError }
    };
}
```

## Middleware de exceções

Exceções inesperadas são registradas **uma vez**, aqui, com a exceção completa. A resposta é
genérica: nenhum detalhe interno (mensagem, stack trace) vai para o cliente.

```csharp
public async Task Invoke(HttpContext context)
{
    try
    {
        await _next(context);
    }
    catch (Exception exception)
    {
        _logger.LogUnhandledException(exception, context.Request.Method, context.Request.Path);

        await WriteResponse(context, HttpStatusCode.InternalServerError, UnexpectedErrorMessage);
    }
}
```

## Program.cs

Lê a configuração do ambiente (`config/appsettings.json`, montado pelo chart) **antes** das
variáveis de ambiente, para que a variável sempre vença. Veja [Configuração](../configuration.md).

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("config/appsettings.json", optional: true, reloadOnChange: false);

builder.Configuration.AddEnvironmentVariables();

builder.Configuration.AddCommandLine(args);
```

## Dockerfile

Build em `sdk:10.0`, execução em `aspnet:10.0` com `USER $APP_UID`: o chart da plataforma exige
`runAsNonRoot` e recusa containers que rodam como root. A aplicação escuta na porta 8080 e o
health check fica em `/health`.

O build copia primeiro só os `.csproj`, os `Directory.*.props` e a `.slnx` e roda o `dotnet restore`;
o código vem depois. Assim a camada do restore fica em cache entre commits e só é refeita quando um
projeto ou uma versão de pacote muda. A etapa final roda `apt-get upgrade` para levar as correções de
segurança do Ubuntu que ainda não chegaram à imagem base, e o Trivy do CI não barra CVEs já corrigidas.

# Fatias e projetos

## Por que fatias verticais

Uma mudança de funcionalidade costuma tocar contrato, regra, integração externa e configuração.
Na Vertical Slice Architecture tudo isso fica junto, numa pasta por ação:

```text
src/Company.SampleService.Application/Features/Campaigns/CheckEligibility/
├── Auth/ForwardUserBearerTokenHandler.cs       # repassa o token do usuário ao serviço externo
├── Contracts/CheckCampaignEligibilityRequest.cs
├── Contracts/CheckCampaignEligibilityResponse.cs
├── Downstream/ICampaignEligibilityApi.cs        # interface Refit
├── Downstream/CampaignEligibilityApiResponse.cs # DTO externo, não sai da fatia
├── Downstream/ICampaignEligibilityClient.cs
├── Downstream/CampaignEligibilityClient.cs      # traduz ApiException, timeout e cancelamento em Result
├── Downstream/CampaignEligibilityClientLogs.cs
├── Errors/CampaignEligibilityErrors.cs
├── Settings/CampaignApiOptions.cs               # validadas na inicialização
├── ICheckCampaignEligibilityUseCase.cs
├── CheckCampaignEligibilityUseCase.cs
├── CheckCampaignEligibilityUseCaseLogs.cs
└── DependencyInjection.cs                       # registra só o que a fatia usa
```

## Criar uma fatia nova

1. Crie `Features/<Contexto>/<Ação>/` com Request, Response, erros, interface e implementação do use case.
2. Se a fatia chama outro serviço, crie a interface Refit e o cliente em `Downstream/`, e as options em `Settings/` com `ValidateOnStart()`.
3. Registre tudo num `DependencyInjection.cs` da fatia e encadeie o método em `Application/DependencyInjection/DependencyInjection.cs`.
4. Exponha a action num controller em `WebApi/Controllers/v1`, recebendo o use case por `[FromServices]`.
5. Escreva os testes unitários (use case e cliente) e o teste integrado do endpoint.

## Use case

```csharp
public async Task<Result<CheckCampaignEligibilityResponse>> ExecuteAsync(
    CheckCampaignEligibilityRequest request,
    CancellationToken cancellationToken)
{
    _logger.LogCheckEligibilityStarted(request.CampaignId, request.Amount);

    var validationError = Validate(request);

    if (validationError is not null)
    {
        _logger.LogCheckEligibilityRejected(request.CampaignId, validationError.Code, validationError.Message);

        return validationError;
    }

    var result = await _client.CheckAsync(request, cancellationToken);

    ...
}
```

## Controller

```csharp
[HttpGet("{campaignId:guid}/eligibility")]
public async Task<ActionResult<ApiResponse<CheckCampaignEligibilityResponse>>> CheckEligibility(
    [FromRoute] Guid campaignId,
    [FromQuery] CheckCampaignEligibilityQuery query,
    [FromServices] ICheckCampaignEligibilityUseCase useCase,
    CancellationToken cancellationToken)
```

`Error.Validation` vira 400, `NotFound` 404, `Conflict` 409 e falhas do serviço externo 502.

## Estilo e analyzer da casa

`src/Company.SampleService.CodeStyle.Analyzers` implementa a regra **FJC0001** (linha em branco entre
statements) e o code fix. O `Directory.Build.props` liga o analyzer a todos os projetos, inclusive
os de teste. Para corrigir automaticamente:

```bash
dotnet format analyzers Company.SampleService.slnx --diagnostics FJC0001
```

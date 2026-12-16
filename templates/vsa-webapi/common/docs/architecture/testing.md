# Testes

| Projeto | Escopo | Bordas substituídas |
| --- | --- | --- |
| `tests/Company.SampleService.UnitTests` | use case, cliente Refit (com `HttpMessageHandler` controlado), handler de token, middleware, accessor do token e o analyzer FJC0001 | dependências por NSubstitute |
| `tests/Company.SampleService.IntegratedTests` | a Web API inteira em memória (`WebApplicationFactory<Program>`), um endpoint por vez, incluindo `/health` e Swagger | API de campanhas (`FakeCampaignApiHandler`) e identidade (esquema de teste que aceita qualquer bearer) |

- Nome: `Given_<Contexto>_When_<Ação>_Then_<Resultado>`; corpo em Arrange / Act / Assert.
- Os unitários espelham a pasta do código (`Application/Features/Campaigns/CheckEligibility/...`).
- Os integrados rodam com `ASPNETCORE_ENVIRONMENT=Test` e usam `appsettings.Test.json`.
- O CI roda os dois projetos e exige cobertura de linhas ≥ 80%.

```bash
dotnet test -c Release
dotnet test -c Release --collect:"XPlat Code Coverage"
```

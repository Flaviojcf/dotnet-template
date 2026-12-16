FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
# Kestrel serves only /health, used by the cluster liveness and readiness probes.
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Primeiro só o que o restore lê (projetos, props e solution): a camada do restore fica em cache
# entre commits e só é refeita quando um desses arquivos muda. O código vem depois.
COPY --parents *.slnx Directory.*.props src/*/*.csproj tests/*/*.csproj ./
RUN dotnet restore "./Company.SampleService.slnx"

COPY . .
RUN dotnet publish "./src/Company.SampleService.Worker/Company.SampleService.Worker.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
# Atualiza os pacotes do sistema da base (ex.: libc) para o Trivy não barrar CVEs já corrigidas.
RUN apt-get update \
    && apt-get upgrade --yes --no-install-recommends \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
# Runs as the non-root app user of the .NET images, as the cluster requires (runAsNonRoot).
USER $APP_UID
ENTRYPOINT ["dotnet", "Company.SampleService.Worker.dll"]

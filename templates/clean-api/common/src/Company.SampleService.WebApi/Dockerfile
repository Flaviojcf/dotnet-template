FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primeiro só o que o restore lê (projetos, props e solution): a camada do restore fica em cache
# entre commits e só é refeita quando um desses arquivos muda. O código vem depois.
COPY --parents *.slnx Directory.*.props src/*/*.csproj tests/*/*.csproj ./
RUN dotnet restore "./Company.SampleService.slnx"

COPY . .
RUN dotnet publish "./src/Company.SampleService.WebApi/Company.SampleService.WebApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
# Atualiza os pacotes do sistema da base (ex.: libc) para o Trivy não barrar CVEs já corrigidas.
#if (usePostgreSql)
# O Npgsql carrega a libgssapi_krb5.so.2 (GSSAPI/Kerberos), que a imagem aspnet não traz.
#endif
RUN apt-get update \
    && apt-get upgrade --yes --no-install-recommends \
#if (usePostgreSql)
    && apt-get install --yes --no-install-recommends libgssapi-krb5-2 \
#endif
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
# The platform chart requires runAsNonRoot: run as the image's non-root user (UID 1654).
USER $APP_UID
ENTRYPOINT ["dotnet", "Company.SampleService.WebApi.dll"]

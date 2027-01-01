# Etapa 1: compila e publica a API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ArenaVirtualAPI.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish ArenaVirtualAPI.csproj -c Release -o /app/publish --no-restore

# Etapa 2: imagem final, só com o runtime (menor e mais segura)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "ArenaVirtualAPI.dll"]
# Build context: repository root (see docker-compose.yml)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first to take advantage of layer caching.
COPY global.json Directory.Build.props ./
COPY src/Mundialito.Domain/Mundialito.Domain.csproj src/Mundialito.Domain/
COPY src/Mundialito.Application/Mundialito.Application.csproj src/Mundialito.Application/
COPY src/Mundialito.Infrastructure/Mundialito.Infrastructure.csproj src/Mundialito.Infrastructure/
COPY src/Mundialito.Api/Mundialito.Api.csproj src/Mundialito.Api/
RUN dotnet restore src/Mundialito.Api/Mundialito.Api.csproj

COPY src/ src/
RUN dotnet publish src/Mundialito.Api/Mundialito.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Mundialito.Api.dll"]

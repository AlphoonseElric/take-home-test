# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src

# Copy csproj files first and restore, so this (slow) layer is cached unless
# dependencies actually change.
COPY src/Fundo.Domain/Fundo.Domain.csproj Fundo.Domain/
COPY src/Fundo.Application/Fundo.Application.csproj Fundo.Application/
COPY src/Fundo.Infrastructure/Fundo.Infrastructure.csproj Fundo.Infrastructure/
COPY src/Fundo.Applications.WebApi/Fundo.Applications.WebApi.csproj Fundo.Applications.WebApi/
RUN dotnet restore Fundo.Applications.WebApi/Fundo.Applications.WebApi.csproj

COPY src/Fundo.Domain/ Fundo.Domain/
COPY src/Fundo.Application/ Fundo.Application/
COPY src/Fundo.Infrastructure/ Fundo.Infrastructure/
COPY src/Fundo.Applications.WebApi/ Fundo.Applications.WebApi/

RUN dotnet publish Fundo.Applications.WebApi/Fundo.Applications.WebApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS runtime
WORKDIR /app

# curl is needed for the container HEALTHCHECK below; the base image doesn't include it.
# Installed while still root, then dropped in favor of a non-root user (aspnet:6.0, unlike
# 8.0+, has no built-in non-root user, so one is created explicitly).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && adduser --disabled-password --gecos "" --uid 5678 appuser

USER appuser

COPY --from=build --chown=appuser:appuser /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "Fundo.Applications.WebApi.dll"]

# ==============================================================================
# Stage 1: Build & Publish (.NET 10 SDK auf Alpine Linux)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Layer-Caching: Zuerst nur Projekt- und Build-Metadaten kopieren und restoren
COPY Directory.Build.props ./
COPY src/NovaWeb.WorkHub.Web/NovaWeb.WorkHub.Web.csproj src/NovaWeb.WorkHub.Web/
RUN dotnet restore src/NovaWeb.WorkHub.Web/NovaWeb.WorkHub.Web.csproj

# Quellcode kopieren und Release-Artefakt kompilieren
COPY src/NovaWeb.WorkHub.Web/ src/NovaWeb.WorkHub.Web/
RUN dotnet publish src/NovaWeb.WorkHub.Web/NovaWeb.WorkHub.Web.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false \
    --no-restore

# ==============================================================================
# Stage 2: Gehärtete Laufzeitumgebung (ASP.NET Core Runtime, Non-Root-User)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app

ARG APP_VERSION=1.0.0-local
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    APP_VERSION=${APP_VERSION}

# Ausführung unter unprivilegiertem Standard-Containerbenutzer (Least Privilege)
USER $APP_UID

COPY --from=build /app/publish ./

EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=3s --start-period=5s --retries=3 \
  CMD wget -qO- http://127.0.0.1:8080/health/live > /dev/null || exit 1

ENTRYPOINT ["dotnet", "NovaWeb.WorkHub.Web.dll"]

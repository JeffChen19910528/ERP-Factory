# syntax=docker/dockerfile:1

# --- Build stage -----------------------------------------------------------
# Multi-stage build: the SDK image restores/builds/publishes; the runtime stage below only ships the
# ASP.NET runtime, keeping the final image small and reducing attack surface (devops-standard: one
# responsibility per container, minimize image size, non-root user).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, using only the ERP.WebHost project graph, so source-only edits don't invalidate the
# restore cache layer.
COPY src/ src/
RUN dotnet restore src/Host/ERP.WebHost/ERP.WebHost.csproj

RUN dotnet publish src/Host/ERP.WebHost/ERP.WebHost.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# --- Runtime stage -----------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Never run as root inside the container (security-standard.md / devops-standard.md). The official .NET
# runtime images ship a built-in unprivileged "app" user (USER $APP_UID) for exactly this purpose.
USER $APP_UID

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "ERP.WebHost.dll"]

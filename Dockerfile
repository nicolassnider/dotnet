# ==============================================================================
# Production Multi-Stage Dockerfile for DotNetMastery.WebApi (.NET 11)
# Implements the 5 core .NET + Docker best practices:
#   1. Listen on port 8080 (.NET 8+ default for non-root containers)
#   2. Run as non-root using Microsoft's built-in USER $APP_UID (UID 1654)
#   3. Copy project files and run `dotnet restore` BEFORE copying source code
#   4. Use exec-form ENTRYPOINT ["dotnet", ...] so PID 1 receives SIGTERM cleanly
#   5. Keep connection strings externalized (use service names, never localhost)
# ==============================================================================

# Stage 1: Restore & Build (Full .NET SDK)
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy shared MSBuild props and project files first to maximize Docker layer caching.
# Source code edits will NOT invalidate the NuGet restore layer.
COPY Directory.Build.props .editorconfig ./
COPY src/DotNetMastery.Core/DotNetMastery.Core.csproj src/DotNetMastery.Core/
COPY src/DotNetMastery.Patterns/DotNetMastery.Patterns.csproj src/DotNetMastery.Patterns/
COPY src/DotNetMastery.DataAndAsync/DotNetMastery.DataAndAsync.csproj src/DotNetMastery.DataAndAsync/
COPY src/DotNetMastery.WebApi/DotNetMastery.WebApi.csproj src/DotNetMastery.WebApi/

RUN dotnet restore src/DotNetMastery.WebApi/DotNetMastery.WebApi.csproj

# Now copy the source tree and publish without repeating NuGet restore
COPY src/ src/
RUN dotnet publish src/DotNetMastery.WebApi/DotNetMastery.WebApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Stage 2: Minimal Runtime Image (ASP.NET Core Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

# .NET 8+ non-root containers listen on port 8080 (unprivileged port > 1024)
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

# Activate the built-in non-root user (UID 1654) for least-privilege execution
# Using numeric $APP_UID ensures compatibility with Kubernetes `runAsNonRoot: true`
USER $APP_UID

# Exec form runs `dotnet` directly as PID 1 so Docker/K8s SIGTERM triggers graceful shutdown
ENTRYPOINT ["dotnet", "DotNetMastery.WebApi.dll"]

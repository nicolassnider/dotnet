# GitHub Copilot Instructions for .NET Mastery

This repository is an educational and architectural reference solution implementing the concepts from `dotnet_tips.md`.

## Key Guidelines

1. **Language & XML Documentation**:
   - Write all code, identifiers, XML docstrings, comments, tests, and repo docs (`README.md`, `AGENTS.md`) in **English**. Keep `dotnet_tips.md` in **Spanish**.
   - Use idiomatic C# naming conventions (`PascalCase` for types/public members, `camelCase` for parameters/locals, `_camelCase` for private fields).
   - Provide complete, valid XML documentation comments (`/// <summary>`, `<inheritdoc />`, `<param>`, `<returns>`) on all public types and members under `src/`. `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is enabled in `Directory.Build.props` for all non-test projects — maintain **0** `CS1591`, `CS1570`, `CS1574`, and `CS0419` warnings.

2. **Language Version & Style**:
   - Target framework: `net11.0` (C# 13+).
   - Use **file-scoped namespaces** (`namespace DotNetMastery...;`).
   - Nullable reference types are enabled: avoid suppressing warnings with `!` unless strictly guaranteed safe.
   - Adhere to the **Vertical Coding Style** when chaining LINQ or fluent builders and honor `.editorconfig` rules (`EnforceCodeStyleInBuild=true`).

3. **Architecture**:
   - `DotNetMastery.Core`: Language fundamentals, keywords, delegates, clean code principles, PBKDF2 hashing, and OWASP mitigations.
   - `DotNetMastery.Patterns`: The top 5 design patterns in .NET (DI, Factory Method, Repository, Strategy, Singleton).
   - `DotNetMastery.DataAndAsync`: Collections, LINQ optimizations (`CountBy`, `OrderBy`/`ThenBy`), the 11 Async Rules, and `ValueTask` hot-path caching.
   - `DotNetMastery.Performance`: Memory leak prevention, `ArrayPool` for LOH, `Span<T>` low/zero-allocation parsing.
   - `DotNetMastery.Cloud`: Multi-cloud abstractions and client implementations for Azure, AWS, and GCP (Storage, Secrets, Messaging, Identity, K8s Health Checks) plus Docker/Container best-practices diagnostics (`Containers/DockerBestPracticesAnalyzer.cs`).
   - `DotNetMastery.WebApi`: ASP.NET Core request lifecycle, OAuth 2.0 / JWT authentication, OWASP security headers & mitigations (BOLA/IDOR, SSRF), custom Correlation ID middleware, secure CORS, native rate limiting, DI lifecycles, graceful shutdown (`HostOptions.ShutdownTimeout`), and container health probes (`/health/live`, `/health/ready`).
   - Root container assets: `Dockerfile`, `.dockerignore`, and `docker-compose.yml`.
   - `DotNetMastery.Cli`: Interactive console runner with micro-benchmarks (`--all` non-interactive mode).
   - `DotNetMastery.Tests`: xUnit tests for all features, Docker asset compliance, and `WebApplicationFactory` integration tests.

4. **Docker & Container Rules (.NET 8+)**:
   - Listen on port `8080` (`ASPNETCORE_HTTP_PORTS=8080`, `EXPOSE 8080`), never port `80`.
   - Run non-root with `USER $APP_UID` (UID `1654`, compatible with Kubernetes `runAsNonRoot: true`).
   - Copy `Directory.Build.props`, `.editorconfig`, and `*.csproj` and run `dotnet restore` before copying source code; keep `.dockerignore` updated.
   - Use JSON exec form `ENTRYPOINT ["dotnet", "<App>.dll"]` so `SIGTERM` triggers graceful shutdown.
   - Never use `localhost` / `127.0.0.1` in containerized connection strings; use service names (e.g., `Host=db`).

5. **Documentation Sync & Markdown Hygiene**:
   - Every new concept in `dotnet_tips.md` must have matching `src/` implementation, xUnit tests, CLI showcase entry, and updated `README.md` / `AGENTS.md` / `.github/copilot-instructions.md`.
   - Use portable relative links in Markdown files — never local `file:///` URIs — and verify TOC anchors match GitHub heading slugs.

6. **Git Branches & Verification**:
   - Keep `main` (release) and `develop` (integration) clean; branch new work off `develop` (`feat/<topic>`, `fix/<topic>`, `docs/<topic>`) with Conventional Commits, merge back into `develop`, and delete merged topic branches.
   - Before completing changes, verify `dotnet build DotNetMastery.sln`, `dotnet test DotNetMastery.sln`, `dotnet run --project src/DotNetMastery.Cli -- --all`, and `docker compose config -q` (if Compose changed).

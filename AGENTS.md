# Agent & LLM Repository Guide (`AGENTS.md`)

This repository is a production-grade educational and practical .NET reference solution that implements and demonstrates all concepts, design patterns, async rules, performance optimizations, and web architectural patterns described in `dotnet_tips.md`.

All code, class identifiers, method names, XML documentation comments, and project documentation are written in **English**.

---

## 1. Solution Architecture & Layout

The repository uses standard .NET enterprise solution conventions organized under `src/` and `tests/`:

```
DotNetMastery/
├── DotNetMastery.sln                  # Primary Visual Studio / .NET CLI solution
├── Directory.Build.props              # Centralized MSBuild config (net11.0, Nullable, XML doc generation for src/)
├── Dockerfile                         # Production multi-stage WebApi image (port 8080, USER $APP_UID, exec ENTRYPOINT)
├── docker-compose.yml                 # WebApi + PostgreSQL Compose stack using service-name DNS (Host=db)
├── .dockerignore                      # Excludes bin/, obj/, .git/, tests/ from Docker build context
├── .editorconfig                      # Code formatting, file-scoped namespaces, style rules
├── .gitignore                         # .NET gitignore rules (ignoring bin/, obj/, .vs/)
├── AGENTS.md                          # Instructions and context for AI agents and LLMs
├── README.md                          # Project documentation and quickstart guide
├── dotnet_tips.md                     # Source technical reference and interview guide
│
├── src/
│   ├── DotNetMastery.Core/            # Fundamentals, keywords, delegates, and clean code
│   │   ├── Fundamentals/
│   │   │   ├── StackVsHeapDemo.cs     # Stack vs Heap, Value vs Reference types semantics
│   │   │   ├── BoxingUnboxingDemo.cs  # Boxing/unboxing mechanics, InvalidCastException
│   │   │   └── KeywordsDemo.cs        # ref/out, const/readonly, var/dynamic, yield, Equals/==, enum/nameof
│   │   ├── Delegates/
│   │   │   └── DelegatesAndLambdasDemo.cs # Action, Func, Predicate, Multicast, Delegates vs Events
│   │   ├── CleanCode/
│   │   │   └── CleanCodePrinciples.cs # KISS, Clever vs Maintainable, Vertical coding style
│   │   └── Security/
│   │       ├── PasswordHasher.cs      # PBKDF2 password hashing with CSPRNG salt & FixedTimeEquals
│   │       └── OwaspMitigations.cs    # IDOR, Parameterized queries, SSRF IP validation
│   │
│   ├── DotNetMastery.Patterns/        # Top 5 Design Patterns in .NET
│   │   ├── DependencyInjection/
│   │   │   └── DependencyInjectionDemo.cs # Tightly-coupled anti-pattern vs Injected abstractions
│   │   ├── FactoryMethod/
│   │   │   └── FactoryMethodDemo.cs   # Factory method with modern C# switch expressions
│   │   ├── Repository/
│   │   │   └── RepositoryPatternDemo.cs # Generic & specialized repository backed by EF Core InMemory
│   │   ├── Strategy/
│   │   │   └── StrategyPatternDemo.cs # Interchangeable algorithms at runtime (payment strategies)
│   │   └── Singleton/
│   │       └── SingletonPatternDemo.cs # Naive vs Thread-safe Lazy<T> vs DI-managed singleton
│   │
│   ├── DotNetMastery.DataAndAsync/    # Collections, LINQ, and Async programming
│   │   ├── Collections/
│   │   │   └── CollectionsAndLinqDemo.cs # IEnumerable vs IQueryable vs List, OrderBy/ThenBy, CountBy (.NET 9+)
│   │   └── Async/
│   │       ├── AsyncRulesDemo.cs      # Implementation and verification of the 11 Async/Await Rules
│   │       └── TaskVsValueTaskDemo.cs # Task<T> heap allocations vs ValueTask<T> zero-alloc fast path
│   │
│   ├── DotNetMastery.Performance/     # High performance, zero-allocations, memory leak prevention
│   │   ├── Memory/
│   │   │   └── MemoryLeaksDemo.cs     # Event leaks/IDisposable, Bounded cache, IMemoryCache, ArrayPool, Closures
│   │   └── Span/
│   │       └── SpanParsingDemo.cs     # Substring heap allocations vs ReadOnlySpan<char> zero allocations
│   │
│   ├── DotNetMastery.Cloud/           # Multi-cloud architecture (Azure, AWS, GCP) & Container diagnostics
│   │   ├── Abstractions/              # IBlobStorageService, ISecretManagerService, IMessageQueueService, ICloudIdentityService
│   │   ├── Azure/                     # Azure Blob Storage, Key Vault, Service Bus, DefaultAzureCredential
│   │   ├── Aws/                       # AWS S3, Secrets Manager, SQS, IAM / IRSA
│   │   ├── Gcp/                       # GCP Cloud Storage, Secret Manager, Cloud Pub/Sub, Workload Identity
│   │   ├── Containers/                # DockerBestPracticesAnalyzer (5 .NET Docker pitfalls) & container runtime info
│   │   ├── Factory/                   # CloudServiceFactory & provider resolution
│   │   └── Health/                    # CloudHealthChecks.cs (CloudStorageHealthCheck for Kubernetes probes)
│   │
│   ├── DotNetMastery.WebApi/          # ASP.NET Core Web API architecture & best practices
│   │   ├── Middleware/
│   │   │   └── CorrelationIdMiddleware.cs # X-Correlation-ID extraction, propagation, and logger scope
│   │   ├── Security/
│   │   │   ├── JwtTokenService.cs     # OAuth 2.0 / JWT issuance & cryptographic validation
│   │   │   └── SecurityHeadersMiddleware.cs # OWASP security headers (CSP, HSTS, X-Content-Type)
│   │   ├── Services/
│   │   │   └── DiLifecycleServices.cs # Transient, Scoped, and Singleton service interfaces and implementation
│   │   ├── Models/
│   │   │   └── CreateUserRequest.cs   # DTOs with DataAnnotations model validation
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs      # Login, JWT protected endpoints, IDOR & SSRF defenses
│   │   │   ├── UsersController.cs     # RESTful CRUD operations with validation
│   │   │   └── DiLifecycleController.cs # Endpoint exposing DI lifecycle behavior and instance IDs
│   │   └── Program.cs                 # Pipeline configuration (JWT, CORS, Rate Limiting, Correlation ID, Routing)
│   │
│   └── DotNetMastery.Cli/             # Interactive console showcase application
│       └── Program.cs                 # Interactive runner with micro-benchmarks and topic demonstrations
│
└── tests/
    └── DotNetMastery.Tests/           # Automated test suite (xUnit)
        ├── CoreTests.cs               # Tests for fundamentals, keywords, delegates, and clean code
        ├── PatternsTests.cs           # Tests for DI, Factory, Repository, Strategy, and Singleton
        ├── DataAndAsyncTests.cs       # Tests for LINQ rules, 11 Async rules, and ValueTask
        ├── PerformanceTests.cs        # Tests for memory leak fixes, bounded cache, and Span parsing
        ├── CloudTests.cs              # Multi-cloud tests for Azure, AWS, and GCP implementations
        ├── DockerTests.cs             # Tests for 5 .NET Docker pitfalls & repo Dockerfile/Compose compliance
        ├── SecurityTests.cs           # Tests for JWT, PBKDF2 hashing, IDOR, SSRF, and OWASP headers
        └── WebApiTests.cs             # Integration tests (WebApplicationFactory) for Web API endpoints & health probes
```

---

## 2. Command Reference

### Build the entire solution
```shell
dotnet build DotNetMastery.sln
```

### Run all automated tests
```shell
dotnet test DotNetMastery.sln
```

### Run the interactive CLI demo
```shell
# Run with interactive menu:
dotnet run --project src/DotNetMastery.Cli

# Or run all demonstrations non-interactively:
dotnet run --project src/DotNetMastery.Cli -- --all
```

### Run the ASP.NET Core Web API
```shell
dotnet run --project src/DotNetMastery.WebApi
```

### Build and run with Docker / Docker Compose
```shell
docker build -t dotnetmastery-webapi .
docker run --rm -p 5000:8080 dotnetmastery-webapi
# Or full stack with Compose:
docker compose up --build
```

---

## 3. Topic Mapping to Source Code & Tests

| Topic from `dotnet_tips.md` | Implementation File | Test File |
|---|---|---|
| **Stack vs Heap & Value vs Reference Types** | `src/DotNetMastery.Core/Fundamentals/StackVsHeapDemo.cs` | `CoreTests.cs` |
| **Boxing & Unboxing** | `src/DotNetMastery.Core/Fundamentals/BoxingUnboxingDemo.cs` | `CoreTests.cs` |
| **Keywords (`ref`, `out`, `const`, `readonly`, `var`, `dynamic`, `yield`, `Equals`, `enum`)** | `src/DotNetMastery.Core/Fundamentals/KeywordsDemo.cs` | `CoreTests.cs` |
| **Delegates, Multicast & Events** | `src/DotNetMastery.Core/Delegates/DelegatesAndLambdasDemo.cs` | `CoreTests.cs` |
| **Clean Code & KISS & Vertical Style** | `src/DotNetMastery.Core/CleanCode/CleanCodePrinciples.cs` | `CoreTests.cs` |
| **Top 5 Design Patterns (DI, Factory, Repo, Strategy, Singleton)** | `src/DotNetMastery.Patterns/` | `PatternsTests.cs` |
| **IEnumerable vs IQueryable vs List** | `src/DotNetMastery.DataAndAsync/Collections/CollectionsAndLinqDemo.cs` | `DataAndAsyncTests.cs` |
| **LINQ (`OrderBy`/`ThenBy`, `CountBy`)** | `src/DotNetMastery.DataAndAsync/Collections/CollectionsAndLinqDemo.cs` | `DataAndAsyncTests.cs` |
| **11 Async / Await Rules** | `src/DotNetMastery.DataAndAsync/Async/AsyncRulesDemo.cs` | `DataAndAsyncTests.cs` |
| **Task vs ValueTask (Hot-Path Caching)** | `src/DotNetMastery.DataAndAsync/Async/TaskVsValueTaskDemo.cs` | `DataAndAsyncTests.cs` |
| **Memory Leaks & Prevention (LOH, ArrayPool, Bounded Cache)** | `src/DotNetMastery.Performance/Memory/MemoryLeaksDemo.cs` | `PerformanceTests.cs` |
| **Span\<T\> & AsSpan() vs Substring()** | `src/DotNetMastery.Performance/Span/SpanParsingDemo.cs` | `PerformanceTests.cs` |
| **ASP.NET Core Middleware & Correlation IDs** | `src/DotNetMastery.WebApi/Middleware/CorrelationIdMiddleware.cs` | `WebApiTests.cs` |
| **Secure CORS & Native Rate Limiting** | `src/DotNetMastery.WebApi/Program.cs` | `WebApiTests.cs` |
| **DI Lifecycles (Transient, Scoped, Singleton)** | `src/DotNetMastery.WebApi/Services/DiLifecycleServices.cs` | `WebApiTests.cs` |
| **Model Binding & Validation** | `src/DotNetMastery.WebApi/Controllers/UsersController.cs` | `WebApiTests.cs` |
| **Cloud Engineering (Azure, AWS, GCP Storage)** | `src/DotNetMastery.Cloud/` | `CloudTests.cs` |
| **Cloud Secrets & Passwordless Identity** | `src/DotNetMastery.Cloud/` | `CloudTests.cs` |
| **Cloud Messaging & K8s Health Checks** | `src/DotNetMastery.Cloud/` | `CloudTests.cs` |
| **OAuth 2.0, OIDC & JWT Bearer Auth** | `src/DotNetMastery.WebApi/Security/JwtTokenService.cs` | `SecurityTests.cs` |
| **OWASP Top 10 (IDOR, Injection, SSRF, Headers)** | `src/DotNetMastery.Core/Security/OwaspMitigations.cs` | `SecurityTests.cs` |
| **Password Hashing (PBKDF2 & Constant-Time)** | `src/DotNetMastery.Core/Security/PasswordHasher.cs` | `SecurityTests.cs` |
| **Docker & Containers (5 Pitfalls, Multi-Stage, Compose)** | `Dockerfile`, `docker-compose.yml`, `src/DotNetMastery.Cloud/Containers/DockerBestPracticesAnalyzer.cs` | `DockerTests.cs`, `WebApiTests.cs` |

---

## 4. Coding, Documentation, Docker & Git Rules

When modifying or expanding code in this repository, follow every rule below:

### Code & Architecture
1. **Target Framework**: .NET 11 (`net11.0`) with C# 13+ language features (`Directory.Build.props`).
2. **Language**: All source code, identifiers, XML doc comments, tests, and repository docs (`README.md`, `AGENTS.md`, `.github/copilot-instructions.md`) are written in **English**. `dotnet_tips.md` is written in **Spanish**.
3. **Nullable Reference Types**: `<Nullable>enable</Nullable>` is enforced across all projects. Do not introduce nullable warnings or suppress with `!` unless guaranteed safe.
4. **Namespaces & Style**: Always use file-scoped namespaces (`namespace DotNetMastery.Core.Fundamentals;`), vertical coding style for LINQ/fluent chains, and `.editorconfig` formatting rules (`EnforceCodeStyleInBuild=true`).
5. **XML Documentation (`src/`)**: `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is enabled for all non-test projects in `Directory.Build.props`. Every public type, member, record parameter, enum member, and constructor under `src/` MUST have valid English XML doc comments (`/// <summary>`, `<param>`, `<returns>`, `<inheritdoc />`) with **0** `CS1591`, `CS1570`, `CS1574`, or `CS0419` warnings.

### Documentation & Repo Synchronization
6. **End-to-End Parity**: Whenever a new topic or section is added to `dotnet_tips.md`, keep the entire repository synchronized:
   - Runnable C# implementation under `src/`
   - Automated xUnit tests under `tests/DotNetMastery.Tests/`
   - Interactive CLI showcase entry in `src/DotNetMastery.Cli/Program.cs` (included in `--all`)
   - Updated architecture trees, topic mapping tables, and test count badges in `README.md`, `AGENTS.md`, and `.github/copilot-instructions.md`
7. **Portable Markdown & Valid Anchors**: Always use relative links (`dotnet_tips.md`, `AGENTS.md`) inside repository Markdown files—never local `file:///` paths. Ensure every Table of Contents anchor in `dotnet_tips.md` matches GitHub heading slugs (preserving Spanish accents).

### Docker & Container Rules (.NET 8+)
8. **5 Non-Negotiable Container Practices**:
   - **Port 8080**: Configure `ASPNETCORE_HTTP_PORTS=8080` and `EXPOSE 8080` (never port `80`).
   - **Non-Root Execution**: Always set `USER $APP_UID` (UID `1654`) in the final stage for least privilege and Kubernetes `runAsNonRoot: true`.
   - **Layer Caching**: Copy `Directory.Build.props`, `.editorconfig`, and `*.csproj` and run `dotnet restore` *before* copying source code; maintain `.dockerignore`.
   - **Graceful Shutdown**: Always use JSON exec form `ENTRYPOINT ["dotnet", "<App>.dll"]` so `dotnet` runs as PID 1 and handles `SIGTERM`.
   - **Container Networking**: Never use `localhost` / `127.0.0.1` in containerized connection strings; use Docker Compose / Kubernetes DNS service names (e.g., `Host=db`).
9. **Health Probes**: Keep `/health/live` and `/health/ready` wired in `DotNetMastery.WebApi` and validated in `WebApiTests.cs`, and keep `Dockerfile` / `docker-compose.yml` passing `DockerTests.cs` (`0` audit findings).

### Git Branches & Verification Gate
10. **Branch Hygiene**: Keep `main` (release) and `develop` (integration) clean and deployable. Perform new features, sections, fixes, or refactors on dedicated branches off `develop` (`feat/<topic>`, `fix/<topic>`, `docs/<topic>`) with Conventional Commits (`feat(...)`, `docs(...)`, `fix(...)`, `chore(...)`), then merge into `develop` and remove merged topic branches. Never push or force-push without explicit user confirmation.
11. **Mandatory Verification Before Finishing**:
    - `dotnet build DotNetMastery.sln` (0 errors, 0 XML doc/style warnings)
    - `dotnet test DotNetMastery.sln` (100% passing)
    - `dotnet run --project src/DotNetMastery.Cli -- --all` (when CLI or demos change)
    - `docker compose config -q` (when `docker-compose.yml` changes)

using DotNetMastery.Cloud.Containers;

namespace DotNetMastery.Tests;

public class DockerTests
{
    [Fact]
    public void AnalyzeDockerfile_WithPort80_ShouldReportDocker001()
    {
        const string dockerfile = """
            FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
            WORKDIR /app
            EXPOSE 80
            USER $APP_UID
            ENTRYPOINT ["dotnet", "MyApi.dll"]
            """;

        var findings = DockerBestPracticesAnalyzer.AnalyzeDockerfile(dockerfile);

        Assert.Contains(findings, f => f.RuleId == DockerBestPracticesAnalyzer.RulePort80);
    }

    [Fact]
    public void AnalyzeDockerfile_WithoutUserOrWithRoot_ShouldReportDocker002()
    {
        const string missingUser = """
            FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
            WORKDIR /app
            EXPOSE 8080
            ENTRYPOINT ["dotnet", "MyApi.dll"]
            """;

        const string explicitRoot = """
            FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
            WORKDIR /app
            EXPOSE 8080
            USER root
            ENTRYPOINT ["dotnet", "MyApi.dll"]
            """;

        Assert.Contains(
            DockerBestPracticesAnalyzer.AnalyzeDockerfile(missingUser),
            f => f.RuleId == DockerBestPracticesAnalyzer.RuleRootUser);

        Assert.Contains(
            DockerBestPracticesAnalyzer.AnalyzeDockerfile(explicitRoot),
            f => f.RuleId == DockerBestPracticesAnalyzer.RuleRootUser);
    }

    [Fact]
    public void AnalyzeDockerfile_WithCopyAllBeforeRestore_ShouldReportDocker003()
    {
        const string badCacheDockerfile = """
            FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
            WORKDIR /src
            COPY . .
            RUN dotnet restore
            RUN dotnet publish -c Release -o /app/publish

            FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
            WORKDIR /app
            EXPOSE 8080
            COPY --from=build /app/publish .
            USER $APP_UID
            ENTRYPOINT ["dotnet", "MyApi.dll"]
            """;

        var findings = DockerBestPracticesAnalyzer.AnalyzeDockerfile(badCacheDockerfile);

        Assert.Single(findings);
        Assert.Equal(DockerBestPracticesAnalyzer.RuleCopyBeforeRestore, findings[0].RuleId);
    }

    [Fact]
    public void AnalyzeDockerfile_WithShellFormEntrypoint_ShouldReportDocker004()
    {
        const string shellEntrypoint = """
            FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
            WORKDIR /app
            EXPOSE 8080
            USER $APP_UID
            ENTRYPOINT dotnet MyApi.dll
            """;

        var findings = DockerBestPracticesAnalyzer.AnalyzeDockerfile(shellEntrypoint);

        Assert.Single(findings);
        Assert.Equal(DockerBestPracticesAnalyzer.RuleShellEntrypoint, findings[0].RuleId);
    }

    [Fact]
    public void AnalyzeDockerfile_CompliantMultiStage_ShouldReturnNoFindings()
    {
        const string compliantDockerfile = """
            FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
            WORKDIR /src
            COPY MyApi.csproj .
            RUN dotnet restore
            COPY . .
            RUN dotnet publish -c Release -o /app/publish --no-restore

            FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
            WORKDIR /app
            ENV ASPNETCORE_HTTP_PORTS=8080
            EXPOSE 8080
            COPY --from=build /app/publish .
            USER $APP_UID
            ENTRYPOINT ["dotnet", "MyApi.dll"]
            """;

        var findings = DockerBestPracticesAnalyzer.AnalyzeDockerfile(compliantDockerfile);

        Assert.Empty(findings);
    }

    [Theory]
    [InlineData("Host=localhost;Port=5432;Database=app")]
    [InlineData("Server=127.0.0.1;Database=app;Trusted_Connection=True;")]
    [InlineData("Data Source=localhost;Initial Catalog=app;")]
    public void AnalyzeConnectionString_WithLocalhostInContainer_ShouldReportDocker005(string connectionString)
    {
        var finding = DockerBestPracticesAnalyzer.AnalyzeConnectionString(connectionString, runningInContainer: true);

        Assert.NotNull(finding);
        Assert.Equal(DockerBestPracticesAnalyzer.RuleLocalhostConnection, finding.RuleId);
    }

    [Fact]
    public void AnalyzeConnectionString_WithComposeServiceName_ShouldReturnNull()
    {
        var finding = DockerBestPracticesAnalyzer.AnalyzeConnectionString(
            "Host=db;Port=5432;Database=mastery;Username=postgres;",
            runningInContainer: true);

        Assert.Null(finding);
    }

    [Fact]
    public void AnalyzeConnectionString_WithLocalhostOutsideContainer_ShouldReturnNull()
    {
        var finding = DockerBestPracticesAnalyzer.AnalyzeConnectionString(
            "Host=localhost;Port=5432;Database=mastery;",
            runningInContainer: false);

        Assert.Null(finding);
    }

    [Fact]
    public void AnalyzeComposeFile_WithPort80AndLocalhost_ShouldReportBothFindings()
    {
        const string badCompose = """
            services:
              api:
                build: .
                ports:
                  - "5000:80"
                environment:
                  ConnectionStrings__DefaultConnection: "Host=localhost;Database=app"
            """;

        var findings = DockerBestPracticesAnalyzer.AnalyzeComposeFile(badCompose);

        Assert.Contains(findings, f => f.RuleId == DockerBestPracticesAnalyzer.RulePort80);
        Assert.Contains(findings, f => f.RuleId == DockerBestPracticesAnalyzer.RuleLocalhostConnection);
    }

    [Fact]
    public void RepositoryDockerAssets_ShouldPassAllBestPracticesAudits()
    {
        string repoRoot = LocateRepositoryRoot();

        string dockerfilePath = Path.Combine(repoRoot, "Dockerfile");
        string composePath = Path.Combine(repoRoot, "docker-compose.yml");
        string dockerIgnorePath = Path.Combine(repoRoot, ".dockerignore");

        Assert.True(File.Exists(dockerfilePath), "Repository Dockerfile must exist.");
        Assert.True(File.Exists(composePath), "Repository docker-compose.yml must exist.");
        Assert.True(File.Exists(dockerIgnorePath), "Repository .dockerignore must exist.");

        var dockerfileFindings = DockerBestPracticesAnalyzer.AnalyzeDockerfile(File.ReadAllText(dockerfilePath));
        Assert.Empty(dockerfileFindings);

        var composeFindings = DockerBestPracticesAnalyzer.AnalyzeComposeFile(File.ReadAllText(composePath));
        Assert.Empty(composeFindings);

        string dockerIgnore = File.ReadAllText(dockerIgnorePath);
        Assert.Contains("**/bin", dockerIgnore);
        Assert.Contains("**/obj", dockerIgnore);
        Assert.Contains("**/.git", dockerIgnore);
    }

    [Fact]
    public void GetRuntimeDiagnostics_ShouldReturnValidProcessMetadata()
    {
        var diagnostics = DockerBestPracticesAnalyzer.GetRuntimeDiagnostics();

        Assert.True(diagnostics.ProcessId > 0);
        Assert.False(string.IsNullOrWhiteSpace(diagnostics.ConfiguredHttpPorts));
        Assert.False(string.IsNullOrWhiteSpace(diagnostics.OperatingSystemDescription));
    }

    private static string LocateRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "DotNetMastery.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate DotNetMastery.sln from test execution directory.");
    }
}

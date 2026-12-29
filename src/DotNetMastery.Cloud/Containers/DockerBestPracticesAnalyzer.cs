using System.Text.RegularExpressions;

namespace DotNetMastery.Cloud.Containers;

/// <summary>
/// Severity level reported by the <see cref="DockerBestPracticesAnalyzer"/>.
/// </summary>
public enum DockerAuditSeverity
{
    /// <summary>Non-blocking best-practice recommendation.</summary>
    Warning,

    /// <summary>Critical configuration defect likely to cause runtime, security, or build failures.</summary>
    Error
}

/// <summary>
/// Represents a single rule violation detected when auditing a Dockerfile,
/// Docker Compose manifest, or containerized connection string.
/// </summary>
public sealed record DockerAuditFinding(
    string RuleId,
    DockerAuditSeverity Severity,
    string Title,
    string Issue,
    string Recommendation);

/// <summary>
/// Snapshot of container-relevant runtime metadata for the current .NET process.
/// </summary>
public sealed record ContainerRuntimeInfo(
    bool IsRunningInContainer,
    string ConfiguredHttpPorts,
    int ProcessId,
    string OperatingSystemDescription);

/// <summary>
/// Programmatically audits Dockerfiles, Docker Compose manifests, and connection strings
/// against the 5 most common .NET containerization pitfalls:
/// <list type="number">
///   <item>DOCKER001 — Mapping or exposing port 80 instead of 8080 (.NET 8+ non-root default).</item>
///   <item>DOCKER002 — Running the container process as root instead of <c>USER $APP_UID</c>.</item>
///   <item>DOCKER003 — Running <c>COPY . .</c> before <c>dotnet restore</c>, breaking Docker layer caching.</item>
///   <item>DOCKER004 — Using shell-form <c>ENTRYPOINT</c> instead of JSON exec-form, blocking <c>SIGTERM</c>.</item>
///   <item>DOCKER005 — Using <c>localhost</c>/<c>127.0.0.1</c> in connection strings inside containers.</item>
/// </list>
/// </summary>
public static partial class DockerBestPracticesAnalyzer
{
    /// <summary>Rule ID for mapping or exposing port 80 instead of 8080 on .NET 8+ images.</summary>
    public const string RulePort80 = "DOCKER001";

    /// <summary>Rule ID for running the container process as root instead of <c>USER $APP_UID</c>.</summary>
    public const string RuleRootUser = "DOCKER002";

    /// <summary>Rule ID for copying the full source tree before <c>dotnet restore</c>.</summary>
    public const string RuleCopyBeforeRestore = "DOCKER003";

    /// <summary>Rule ID for using shell-form <c>ENTRYPOINT</c> instead of JSON exec form.</summary>
    public const string RuleShellEntrypoint = "DOCKER004";

    /// <summary>Rule ID for referencing <c>localhost</c>/<c>127.0.0.1</c> in containerized connection strings.</summary>
    public const string RuleLocalhostConnection = "DOCKER005";

    /// <summary>
    /// Audits a Dockerfile's text content against .NET 8+ container best practices.
    /// </summary>
    public static IReadOnlyList<DockerAuditFinding> AnalyzeDockerfile(string dockerfileContent)
    {
        ArgumentNullException.ThrowIfNull(dockerfileContent);

        var findings = new List<DockerAuditFinding>();
        var instructions = ParseNormalizedInstructions(dockerfileContent);

        if (instructions.Count == 0)
        {
            return findings;
        }

        // Split instructions into build stages separated by FROM
        var stages = SplitIntoStages(instructions);
        var finalStage = stages[^1];

        CheckPort80InDockerfile(finalStage, findings);
        CheckNonRootUser(finalStage, findings);
        CheckCopyBeforeRestore(stages, findings);
        CheckExecFormEntrypoint(finalStage, findings);

        return findings;
    }

    /// <summary>
    /// Audits a Docker Compose YAML file for .NET 8+ port 80 mappings and containerized <c>localhost</c> connection strings.
    /// </summary>
    public static IReadOnlyList<DockerAuditFinding> AnalyzeComposeFile(string composeContent)
    {
        ArgumentNullException.ThrowIfNull(composeContent);

        var findings = new List<DockerAuditFinding>();
        var lines = composeContent.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

        bool flaggedPort80 = false;
        bool flaggedLocalhost = false;

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.StartsWith('#'))
            {
                continue;
            }

            // Strip inline comments
            int commentIndex = line.IndexOf(" #", StringComparison.Ordinal);
            if (commentIndex >= 0)
            {
                line = line[..commentIndex].Trim();
            }

            if (!flaggedPort80 && ComposePort80Regex().IsMatch(line))
            {
                flaggedPort80 = true;
                findings.Add(new DockerAuditFinding(
                    RulePort80,
                    DockerAuditSeverity.Error,
                    "Port 80 mapped instead of 8080 (.NET 8+)",
                    $"Detected container port mapping to port 80 in '{line}'. Official .NET 8+ images listen on port 8080 by default.",
                    "Map the host port to container port 8080 (e.g., \"5000:8080\")."));
            }

            if (!flaggedLocalhost &&
                line.Contains("ConnectionStrings", StringComparison.OrdinalIgnoreCase) &&
                LocalhostConnectionRegex().IsMatch(line))
            {
                flaggedLocalhost = true;
                findings.Add(new DockerAuditFinding(
                    RuleLocalhostConnection,
                    DockerAuditSeverity.Error,
                    "localhost used in containerized connection string",
                    $"Detected loopback address in '{line}'. Inside a container, localhost refers to the container itself.",
                    "Replace localhost with the Docker Compose service name (e.g., Host=db;Database=app)."));
            }
        }

        return findings;
    }

    /// <summary>
    /// Validates a database or service connection string intended for execution inside a container.
    /// </summary>
    public static DockerAuditFinding? AnalyzeConnectionString(string connectionString, bool runningInContainer = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        if (!runningInContainer)
        {
            return null;
        }

        if (LocalhostConnectionRegex().IsMatch(connectionString))
        {
            return new DockerAuditFinding(
                RuleLocalhostConnection,
                DockerAuditSeverity.Error,
                "localhost used in containerized connection string",
                "Inside a Docker container, localhost (127.0.0.1 / ::1) points to the container's own loopback interface, not the host or sibling containers.",
                "Use the Docker Compose or Kubernetes DNS service name (e.g., Host=db;Port=5432;Database=app).");
        }

        return null;
    }

    /// <summary>
    /// Inspects standard .NET container environment variables for runtime diagnostics.
    /// </summary>
    public static ContainerRuntimeInfo GetRuntimeDiagnostics()
    {
        bool isContainer = string.Equals(
            Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"),
            "true",
            StringComparison.OrdinalIgnoreCase);

        string httpPorts = Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
            ?? (isContainer ? "8080 (default)" : "5000 (local default)");

        return new ContainerRuntimeInfo(
            IsRunningInContainer: isContainer,
            ConfiguredHttpPorts: httpPorts,
            ProcessId: Environment.ProcessId,
            OperatingSystemDescription: System.Runtime.InteropServices.RuntimeInformation.OSDescription);
    }

    private static void CheckPort80InDockerfile(IReadOnlyList<string> finalStage, List<DockerAuditFinding> findings)
    {
        bool exposesPort80 = finalStage.Any(instr =>
            (instr.StartsWith("EXPOSE ", StringComparison.OrdinalIgnoreCase) && ExposePort80Regex().IsMatch(instr)) ||
            (instr.StartsWith("ENV ", StringComparison.OrdinalIgnoreCase) && EnvPort80Regex().IsMatch(instr)));

        if (exposesPort80)
        {
            findings.Add(new DockerAuditFinding(
                RulePort80,
                DockerAuditSeverity.Error,
                "Port 80 configured instead of 8080 (.NET 8+)",
                "Official .NET 8+ ASP.NET Core images listen on port 8080 so non-root users can bind without elevated privileges.",
                "Use EXPOSE 8080, ASPNETCORE_HTTP_PORTS=8080, and map container port 8080 (docker run -p 5000:8080)."));
        }
    }

    private static void CheckNonRootUser(IReadOnlyList<string> finalStage, List<DockerAuditFinding> findings)
    {
        string? lastUserInstruction = finalStage
            .LastOrDefault(instr => instr.StartsWith("USER ", StringComparison.OrdinalIgnoreCase));

        if (lastUserInstruction is null)
        {
            findings.Add(new DockerAuditFinding(
                RuleRootUser,
                DockerAuditSeverity.Error,
                "Container runs as root (missing USER instruction)",
                "No USER directive was found in the final stage. The application process will run as root.",
                "Add `USER $APP_UID` before ENTRYPOINT to activate Microsoft's built-in non-root user (UID 1654)."));
            return;
        }

        string userValue = lastUserInstruction["USER ".Length..].Trim();
        if (userValue.Equals("root", StringComparison.OrdinalIgnoreCase) ||
            userValue.Equals("0", StringComparison.OrdinalIgnoreCase) ||
            userValue.StartsWith("0:", StringComparison.OrdinalIgnoreCase))
        {
            findings.Add(new DockerAuditFinding(
                RuleRootUser,
                DockerAuditSeverity.Error,
                "Container explicitly configured to run as root",
                $"Final stage specifies '{lastUserInstruction}', granting root privileges to the API process.",
                "Switch to `USER $APP_UID` (UID 1654) for least-privilege execution and Kubernetes runAsNonRoot compliance."));
        }
    }

    private static void CheckCopyBeforeRestore(IReadOnlyList<List<string>> stages, List<DockerAuditFinding> findings)
    {
        foreach (var stage in stages)
        {
            int firstBroadCopyIndex = -1;
            int firstRestoreIndex = -1;

            for (int i = 0; i < stage.Count; i++)
            {
                string instr = stage[i];

                if (firstBroadCopyIndex == -1 && BroadCopyRegex().IsMatch(instr))
                {
                    firstBroadCopyIndex = i;
                }

                if (firstRestoreIndex == -1 &&
                    instr.StartsWith("RUN ", StringComparison.OrdinalIgnoreCase) &&
                    instr.Contains("dotnet restore", StringComparison.OrdinalIgnoreCase))
                {
                    firstRestoreIndex = i;
                }
            }

            if (firstRestoreIndex >= 0 && firstBroadCopyIndex >= 0 && firstBroadCopyIndex < firstRestoreIndex)
            {
                findings.Add(new DockerAuditFinding(
                    RuleCopyBeforeRestore,
                    DockerAuditSeverity.Error,
                    "Full source copied before dotnet restore (broken layer cache)",
                    "Executing `COPY . .` prior to `RUN dotnet restore` invalidates the NuGet restore layer whenever any source file changes.",
                    "Copy Directory.Build.props and *.csproj files first, run `dotnet restore`, and only then copy the rest of the source tree."));
                return;
            }
        }
    }

    private static void CheckExecFormEntrypoint(IReadOnlyList<string> finalStage, List<DockerAuditFinding> findings)
    {
        string? entrypoint = finalStage
            .LastOrDefault(instr => instr.StartsWith("ENTRYPOINT ", StringComparison.OrdinalIgnoreCase));

        if (entrypoint is null)
        {
            return;
        }

        string args = entrypoint["ENTRYPOINT ".Length..].Trim();
        if (!args.StartsWith('['))
        {
            findings.Add(new DockerAuditFinding(
                RuleShellEntrypoint,
                DockerAuditSeverity.Error,
                "Shell-form ENTRYPOINT blocks SIGTERM graceful shutdown",
                $"'{entrypoint}' wraps dotnet inside `/bin/sh -c` as PID 1, which often fails to forward SIGTERM and causes Docker to SIGKILL after 10 seconds.",
                "Use JSON exec form: `ENTRYPOINT [\"dotnet\", \"YourApi.dll\"]` so dotnet runs directly as PID 1."));
        }
    }

    private static List<string> ParseNormalizedInstructions(string content)
    {
        var result = new List<string>();
        var rawLines = content.Split(['\r', '\n']);
        string accumulator = string.Empty;

        foreach (string rawLine in rawLines)
        {
            string trimmed = rawLine.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#'))
            {
                continue;
            }

            if (trimmed.EndsWith('\\'))
            {
                accumulator += trimmed[..^1].TrimEnd() + " ";
                continue;
            }

            string fullLine = (accumulator + trimmed).Trim();
            accumulator = string.Empty;
            result.Add(fullLine);
        }

        if (!string.IsNullOrWhiteSpace(accumulator))
        {
            result.Add(accumulator.Trim());
        }

        return result;
    }

    private static List<List<string>> SplitIntoStages(IReadOnlyList<string> instructions)
    {
        var stages = new List<List<string>>();
        List<string>? current = null;

        foreach (string instr in instructions)
        {
            if (instr.StartsWith("FROM ", StringComparison.OrdinalIgnoreCase))
            {
                current = [instr];
                stages.Add(current);
            }
            else if (current is not null)
            {
                current.Add(instr);
            }
        }

        if (stages.Count == 0)
        {
            stages.Add([.. instructions]);
        }

        return stages;
    }

    [GeneratedRegex(@"\b80(/tcp|/udp)?\b", RegexOptions.IgnoreCase)]
    private static partial Regex ExposePort80Regex();

    [GeneratedRegex(@"(ASPNETCORE_HTTP_PORTS\s*=\s*[""']?80\b|ASPNETCORE_URLS\s*=\s*[""']?https?://[^:\s""']+:80\b)", RegexOptions.IgnoreCase)]
    private static partial Regex EnvPort80Regex();

    [GeneratedRegex(@"^COPY\s+(?:--[^\s]+\s+)*\.\s+", RegexOptions.IgnoreCase)]
    private static partial Regex BroadCopyRegex();

    [GeneratedRegex(@"['""]?\d+:80(['""]|\s|$)", RegexOptions.IgnoreCase)]
    private static partial Regex ComposePort80Regex();

    [GeneratedRegex(@"(Host|Server|Data Source)\s*=\s*(localhost|127\.0\.0\.1|\[::1\]|::1)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LocalhostConnectionRegex();
}

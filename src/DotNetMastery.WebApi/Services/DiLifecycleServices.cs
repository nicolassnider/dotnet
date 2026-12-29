namespace DotNetMastery.WebApi.Services;

/// <summary>
/// Transient service contract: a new instance is created every time it is resolved from the DI container.
/// </summary>
public interface ITransientOperation
{
    /// <summary>Gets the unique identifier generated when this service instance was instantiated.</summary>
    Guid OperationId { get; }
}

/// <summary>
/// Scoped service contract: a single instance is shared across all injections within the same HTTP request.
/// </summary>
public interface IScopedOperation
{
    /// <summary>Gets the unique identifier generated when this service instance was instantiated.</summary>
    Guid OperationId { get; }
}

/// <summary>
/// Singleton service contract: a single instance is created once and shared application-wide across all requests.
/// </summary>
public interface ISingletonOperation
{
    /// <summary>Gets the unique identifier generated when this service instance was instantiated.</summary>
    Guid OperationId { get; }
}

/// <summary>
/// Concrete operation service implementing all three DI lifecycle interfaces with a per-instance <see cref="Guid"/>.
/// </summary>
public class OperationService : ITransientOperation, IScopedOperation, ISingletonOperation
{
    /// <inheritdoc />
    public Guid OperationId { get; } = Guid.NewGuid();
}

/// <summary>
/// Composite service aggregating one instance of each DI lifecycle for inspection or reporting.
/// </summary>
public class DiLifecycleReportService
{
    /// <summary>Gets the injected transient operation instance.</summary>
    public ITransientOperation TransientService { get; }

    /// <summary>Gets the injected scoped operation instance.</summary>
    public IScopedOperation ScopedService { get; }

    /// <summary>Gets the injected singleton operation instance.</summary>
    public ISingletonOperation SingletonService { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="DiLifecycleReportService"/>.
    /// </summary>
    /// <param name="transientService">Transient operation dependency.</param>
    /// <param name="scopedService">Scoped operation dependency.</param>
    /// <param name="singletonService">Singleton operation dependency.</param>
    public DiLifecycleReportService(
        ITransientOperation transientService,
        IScopedOperation scopedService,
        ISingletonOperation singletonService)
    {
        TransientService = transientService;
        ScopedService = scopedService;
        SingletonService = singletonService;
    }
}

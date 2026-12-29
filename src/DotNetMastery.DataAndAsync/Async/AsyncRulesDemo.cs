namespace DotNetMastery.DataAndAsync.Async;

/// <summary>
/// Implements and demonstrates the 11 Essential Rules of Async/Await in .NET.
/// </summary>
public static class AsyncRulesDemo
{
    // ==========================================
    // Rule 1: Never block async code (.Result / .Wait())
    // ==========================================

    /// <summary>
    /// ✅ Rule 1: Always await tasks asynchronously rather than using .Result or .Wait(),
    /// which blocks the calling thread and risks synchronization context deadlocks.
    /// </summary>
    public static async Task<string> Rule1_FetchDataNonBlockingAsync()
    {
        await Task.Delay(10);
        return "Async data fetched cleanly";
    }

    // ==========================================
    // Rule 2: Never return async void for tasks (Task only)
    // ==========================================

    /// <summary>
    /// ✅ Rule 2: Methods returning Task can be awaited, observed, and their exceptions handled.
    /// Async void should only be used for UI event handlers.
    /// </summary>
    public static async Task Rule2_ProcessTaskAsync()
    {
        await Task.Delay(10);
    }

    // ==========================================
    // Rule 3: Execute independent tasks in parallel with Task.WhenAll
    // ==========================================

    /// <summary>
    /// ✅ Rule 3: Start independent async operations concurrently and await them together.
    /// </summary>
    public static async Task<(int first, string second)> Rule3_RunInParallelAsync()
    {
        Task<int> taskA = FetchNumberAsync(10);
        Task<string> taskB = FetchTextAsync("Sample");

        await Task.WhenAll(taskA, taskB);

        return (await taskA, await taskB);
    }

    // ==========================================
    // Rule 4: Do not wrap async I/O in Task.Run
    // ==========================================

    /// <summary>
    /// ✅ Rule 4: Asynchronous I/O operations already yield thread execution via OS I/O completion ports (IOCP).
    /// Wrapping true async I/O in Task.Run wastes a thread-pool thread just to await another thread.
    /// <para>
    /// <b>Note on Demo:</b> In this demo, <see cref="Task.Delay(int)"/> acts as a lightweight asynchronous timer.
    /// In production code, true async I/O refers to hardware/network operations like <c>HttpClient.SendAsync()</c>,
    /// <c>FileStream.ReadAsync()</c>, or <c>DbCommand.ExecuteReaderAsync()</c>.
    /// </para>
    /// </summary>
    public static async Task<string> Rule4_DirectAsyncIoAsync()
    {
        // Direct non-blocking call without Task.Run overhead
        await Task.Delay(10);
        return "I/O Completed";
    }

    // ==========================================
    // Rule 5: Use ConfigureAwait(false) in library code
    // ==========================================

    /// <summary>
    /// ✅ Rule 5: In reusable non-UI library code, ConfigureAwait(false) avoids
    /// capturing the current SynchronizationContext, yielding higher throughput and preventing deadlocks.
    /// </summary>
    public static async Task<int> Rule5_LibraryMethodWithConfigureAwaitAsync()
    {
        await Task.Delay(10).ConfigureAwait(false);
        return 42;
    }

    // ==========================================
    // Rule 6: Keep async all the way up the stack
    // ==========================================

    /// <summary>
    /// ✅ Rule 6: Async should propagate end-to-end (controller -> service -> repository).
    /// </summary>
    public static async Task<string> Rule6_AsyncAllTheWayAsync()
    {
        return await StepTwoAsync();

        static async Task<string> StepTwoAsync() => await StepThreeAsync();
        static async Task<string> StepThreeAsync()
        {
            await Task.Delay(5);
            return "Propagated successfully";
        }
    }

    // ==========================================
    // Rule 7: Always observe and handle task exceptions
    // ==========================================

    /// <summary>
    /// ✅ Rule 7: Awaiting a faulted task unwraps the AggregateException to the first original exception,
    /// enabling clear and predictable error handling.
    /// </summary>
    public static async Task<bool> Rule7_HandleTaskExceptionAsync()
    {
        try
        {
            await FaultyOperationAsync();
            return false;
        }
        catch (InvalidOperationException)
        {
            // Successfully caught and handled
            return true;
        }

        static async Task FaultyOperationAsync()
        {
            await Task.Delay(5);
            throw new InvalidOperationException("Simulated fault");
        }
    }

    // ==========================================
    // Rule 8: Do not mark synchronous methods as async
    // ==========================================

    /// <summary>
    /// ✅ Rule 8: If a method does not await anything, do not make it async.
    /// Return the value directly or Task.FromResult/CompletedTask to avoid state machine compilation.
    /// </summary>
    public static Task<string> Rule8_SynchronousFastPath(string cachedValue)
    {
        return Task.FromResult(cachedValue);
    }

    // ==========================================
    // Rule 9: Pass CancellationToken to long-running operations & propagate cancellation
    // ==========================================

    /// <summary>
    /// ✅ Rule 9: Propagate CancellationToken to allow responsive resource cleanup.
    /// <para>
    /// <b>Idiomatic .NET Cancellation Rule:</b> In asynchronous methods, cancellation should naturally propagate
    /// via <see cref="OperationCanceledException"/> (or <see cref="TaskCanceledException"/>).
    /// Do NOT swallow cancellation exceptions at lower library levels, as this hides cancellation status from orchestrators.
    /// Only top-level execution boundaries (e.g., background message loops or API controllers) should catch and translate it.
    /// </para>
    /// </summary>
    public static async Task<bool> Rule9_CancellableWorkAsync(CancellationToken cancellationToken)
    {
        // Cancellation tokens should be passed to downstream asynchronous methods.
        // If cancelled, Task.Delay throws OperationCanceledException directly to signal cancellation.
        await Task.Delay(500, cancellationToken);
        return true;
    }

    /// <summary>
    /// Demonstrates catching <see cref="OperationCanceledException"/> strictly at an execution boundary
    /// (such as a worker loop) to translate cancellation into a clean boolean exit flag.
    /// </summary>
    public static async Task<bool> Rule9_TryExecuteWithCancellationBoundaryAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await Rule9_CancellableWorkAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Handled cleanly at the boundary
            return false;
        }
    }

    // ==========================================
    // Rule 10: Avoid sequential await in loops; throttle concurrency when needed
    // ==========================================

    /// <summary>
    /// ✅ Rule 10: Instead of awaiting each iteration sequentially, launch independent operations concurrently.
    /// <para>
    /// <b>Caution on Unbounded Concurrency:</b> <see cref="Task.WhenAll(IEnumerable{Task})"/> is ideal for small,
    /// bounded sets of operations. However, launching thousands of tasks at once without limits can exhaust database
    /// connection pools, socket handles, or memory. For large or dynamic collections, use bounded concurrency via
    /// <see cref="Parallel.ForEachAsync{TSource}(IEnumerable{TSource}, ParallelOptions, Func{TSource, CancellationToken, ValueTask})"/>.
    /// </para>
    /// </summary>
    public static async Task<List<int>> Rule10_ParallelLoopAsync(IEnumerable<int> ids)
    {
        var tasks = ids.Select(FetchNumberAsync);
        int[] results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    /// <summary>
    /// Demonstrates bounded concurrency with <see cref="Parallel.ForEachAsync{TSource}(IEnumerable{TSource}, ParallelOptions, Func{TSource, CancellationToken, ValueTask})"/> to avoid exhausting downstream resources.
    /// </summary>
    public static async Task<List<int>> Rule10_ParallelLoopBoundedAsync(IEnumerable<int> ids, int maxDegreeOfParallelism = 4)
    {
        var results = new System.Collections.Concurrent.ConcurrentBag<int>();
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism
        };

        await Parallel.ForEachAsync(ids, options, async (id, ct) =>
        {
            int calculated = await FetchNumberAsync(id);
            results.Add(calculated);
        });

        return results.OrderBy(x => x).ToList();
    }

    // ==========================================
    // Rule 11: Stream results concurrently with Task.WhenEach (.NET 9+)
    // ==========================================

    /// <summary>
    /// ✅ Rule 11: Task.WhenEach yields completed tasks as they finish, without waiting
    /// for all other tasks or maintaining completion order.
    /// </summary>
    public static async Task<List<string>> Rule11_StreamWithWhenEachAsync(IEnumerable<Task<string>> tasks)
    {
        var completedResults = new List<string>();

        await foreach (Task<string> finishedTask in Task.WhenEach(tasks))
        {
            completedResults.Add(await finishedTask);
        }

        return completedResults;
    }

    // Internal helper methods
    private static async Task<int> FetchNumberAsync(int value)
    {
        await Task.Delay(5);
        return value * 2;
    }

    private static async Task<string> FetchTextAsync(string value)
    {
        await Task.Delay(5);
        return $"Processed_{value}";
    }
}
